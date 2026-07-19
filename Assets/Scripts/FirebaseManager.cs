using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

#if FIREBASE_ENABLED
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
#if FIREBASE_REALTIME_DATABASE
using Firebase.Database;
#endif
#endif

/// <summary>
/// Handles Firebase initialization, authentication (sign up / sign in with username + password), and gameplay data logging.
/// Uses username + password only in the UI; Firebase Auth requires an email, so we use a synthetic email (username@fantasylegends.local).
/// Works with the Firebase Unity SDK when FIREBASE_ENABLED is defined in Scripting Define Symbols.
/// </summary>
public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance { get; private set; }

    /// <summary>Surfaces inner Firebase errors (AggregateException often only shows "One or more errors occurred").</summary>
    private static string FormatFirebaseTaskException(Exception ex)
    {
        if (ex == null)
            return "Unknown error.";
        if (ex is AggregateException agg)
        {
            var sb = new StringBuilder();
            foreach (var inner in agg.Flatten().InnerExceptions)
            {
                if (sb.Length > 0) sb.Append(" | ");
                sb.Append(inner.GetType().Name).Append(": ").Append(inner.Message);
            }
            return sb.Length > 0 ? sb.ToString() : ex.Message;
        }
        if (ex.InnerException != null)
            return ex.GetType().Name + ": " + ex.Message + " -> " + FormatFirebaseTaskException(ex.InnerException);
        return ex.GetType().Name + ": " + ex.Message;
    }

    /// <summary>Synthetic email domain used for Firebase Auth (Firebase has no native username provider).</summary>
    private const string UsernameEmailSuffix = "@fantasylegends.local";

    /// <summary>Global round slots under users/{userId}/rounds/1..12 (4 chapters × 3 rounds).</summary>
    public const int RealtimeRoundRecordCount = GameChapterConfig.TotalGlobalRounds;

    [Header("Auth State (read-only)")]
    [SerializeField] private bool isInitialized = false;
    [SerializeField] private bool isLoggedIn = false;
    [SerializeField] private string currentUserId = "";
    [SerializeField] private string currentUserEmail = "";
    [SerializeField] private string currentUserName = "";

#if FIREBASE_ENABLED
    private FirebaseAuth auth;
    private FirebaseUser user;
    private FirebaseFirestore db;

    [Header("Firestore (optional)")]
    [Tooltip("If false, per-round stats will NOT be written to Firestore (Realtime Database saves still work). Use this to avoid build-only crashes from Firestore writes.")]
    [SerializeField] private bool enableFirestoreRoundStats = false;
#if FIREBASE_REALTIME_DATABASE
    [Header("Realtime Database (optional)")]
    [Tooltip("Leave empty to use default from config. Set to e.g. https://your-project-default-rtdb.firebaseio.com if you get 'Database URL not set'.")]
    [SerializeField] private string databaseUrl = "";
    private FirebaseDatabase database;
    private bool _bindingRealtimeDb;
#endif
#endif

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

#if FIREBASE_ENABLED
        InitializeFirebase();
#else
        Debug.Log("[FirebaseManager] Firebase not enabled. Define FIREBASE_ENABLED and add Firebase SDK to use online features.");
#endif
    }

    public bool IsInitialized => isInitialized;
    public bool IsLoggedIn => isLoggedIn;
    public string CurrentUserId => currentUserId;
    public string CurrentUserEmail => currentUserEmail;
    /// <summary>Display name / username of the current user (what they signed up with).</summary>
    public string CurrentUsername => currentUserName;

    /// <summary>
    /// Validate username: letters, numbers, underscore; 3–24 chars. Returns error message or null if valid.
    /// Always available (works even when FIREBASE_ENABLED is not defined) so UI can validate without Firebase.
    /// </summary>
    public static string ValidateUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return "Username is required.";
        string s = username.Trim();
        if (s.Length < 3) return "Username must be at least 3 characters.";
        if (s.Length > 24) return "Username must be at most 24 characters.";
        foreach (char c in s)
        {
            if (!char.IsLetterOrDigit(c) && c != '_')
                return "Username can only contain letters, numbers, and underscore.";
        }
        return null;
    }

#if FIREBASE_ENABLED
    private void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                isInitialized = true;

                auth.StateChanged += OnAuthStateChanged;
                OnAuthStateChanged(this, null);

#if FIREBASE_REALTIME_DATABASE
                // Defer RTDB binding so native Futures are not stacked with CheckAndFixDependencies on the same frame (reduces "Future still exists" warnings).
                StartCoroutine(DeferredRealtimeDatabaseBind());
#endif

                Debug.Log("[FirebaseManager] Firebase initialized successfully.");
            }
            else
            {
                Debug.LogError($"[FirebaseManager] Could not resolve all Firebase dependencies: {dependencyStatus}");
            }
        });
    }

#if FIREBASE_REALTIME_DATABASE
    /// <summary>Binds Realtime Database after a couple of frames so native setup does not overlap dependency resolution Futures.</summary>
    private IEnumerator DeferredRealtimeDatabaseBind()
    {
        yield return null;
        yield return null;
        TryEnsureRealtimeDatabase();
    }

    /// <summary>
    /// Lazily binds the Realtime Database client. Uses <see cref="databaseUrl"/> when set; otherwise DefaultInstance,
    /// then https://&lt;projectId&gt;-default-rtdb.firebaseio.com when ProjectId is available.
    /// </summary>
    private bool TryEnsureRealtimeDatabase()
    {
        if (database != null)
            return true;
        if (FirebaseApp.DefaultInstance == null)
            return false;
        if (_bindingRealtimeDb)
            return false;

        _bindingRealtimeDb = true;
        try
        {
            try
            {
                database = string.IsNullOrEmpty(databaseUrl)
                    ? FirebaseDatabase.DefaultInstance
                    : FirebaseDatabase.GetInstance(FirebaseApp.DefaultInstance, databaseUrl);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FirebaseManager] Realtime Database primary init failed: {e.Message}");
            }

            if (database == null)
            {
                string pid = FirebaseApp.DefaultInstance.Options != null ? FirebaseApp.DefaultInstance.Options.ProjectId : null;
                if (!string.IsNullOrEmpty(pid))
                {
                    try
                    {
                        string autoUrl = $"https://{pid}-default-rtdb.firebaseio.com";
                        database = FirebaseDatabase.GetInstance(FirebaseApp.DefaultInstance, autoUrl);
                        Debug.Log($"[FirebaseManager] Realtime Database URL: {autoUrl}");
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[FirebaseManager] Realtime Database auto URL failed: {e.Message}. Set Database Url on the FirebaseManager component.");
                    }
                }
            }

            return database != null;
        }
        finally
        {
            _bindingRealtimeDb = false;
        }
    }

    /// <summary>Force-bind the Realtime Database client (safe to call repeatedly).</summary>
    public bool TryBindRealtimeDatabase() => TryEnsureRealtimeDatabase();

    /// <summary>True when the RTDB client is bound and a user is signed in (writes to users/&lt;uid&gt;/… are allowed).</summary>
    public bool IsRealtimeDatabaseReadyForUser => database != null && isLoggedIn && !string.IsNullOrEmpty(currentUserId);
#endif

    private void OnAuthStateChanged(object sender, EventArgs e)
    {
        if (auth == null) return;

        if (auth.CurrentUser != user)
        {
            bool signedIn = auth.CurrentUser != null;
            if (!signedIn && user != null)
            {
                Debug.Log("[FirebaseManager] Signed out.");
            }

            user = auth.CurrentUser;
            isLoggedIn = signedIn;
            currentUserId = signedIn ? user.UserId : "";
            currentUserEmail = signedIn ? user.Email : "";
            currentUserName = signedIn && user != null && !string.IsNullOrEmpty(user.DisplayName) ? user.DisplayName : "";

            if (signedIn)
            {
                Debug.Log($"[FirebaseManager] Signed in: {currentUserName} ({currentUserId})");
#if FIREBASE_REALTIME_DATABASE
                StartCoroutine(EnsureRealtimeDatabaseAfterAuth());
#endif
            }
        }
    }

#if FIREBASE_REALTIME_DATABASE
    /// <summary>Bind RTDB after auth so writes work even if sign-in completed after the initial deferred bind.</summary>
    private IEnumerator EnsureRealtimeDatabaseAfterAuth()
    {
        yield return null;
        if (TryEnsureRealtimeDatabase())
            Debug.Log("[FirebaseManager] Realtime Database ready for writes (users/" + currentUserId + "/…).");
    }
#endif

    /// <summary>Convert username to the internal email used for Firebase Auth.</summary>
    private static string UsernameToInternalEmail(string username)
    {
        if (string.IsNullOrWhiteSpace(username)) return "";
        return username.Trim().ToLowerInvariant() + UsernameEmailSuffix;
    }

    /// <summary>
    /// Create a new account with username and password only (no email shown to the player).
    /// Firebase uses a synthetic email internally. onComplete(success, errorMessage).
    /// </summary>
    public void SignUp(string username, string password, Action<bool, string> onComplete)
    {
        string validation = ValidateUsername(username);
        if (validation != null)
        {
            onComplete?.Invoke(false, validation);
            return;
        }
        if (string.IsNullOrEmpty(password) || password.Length < 6)
        {
            onComplete?.Invoke(false, "Password must be at least 6 characters.");
            return;
        }

        if (!isInitialized)
        {
            onComplete?.Invoke(false, "Firebase not initialized.");
            return;
        }

        string internalEmail = UsernameToInternalEmail(username);
        string displayName = username.Trim();

        auth.CreateUserWithEmailAndPasswordAsync(internalEmail, password).ContinueWithOnMainThread((System.Threading.Tasks.Task<Firebase.Auth.AuthResult> task) =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string error = task.Exception != null ? task.Exception.ToString() : "Unknown error.";
                if (error.Contains("EMAIL_EXISTS") || error.Contains("already in use"))
                    error = "That username is already taken.";
                Debug.LogError($"[FirebaseManager] SignUp failed: {error}");
                onComplete?.Invoke(false, error);
                return;
            }

            Firebase.Auth.AuthResult authResult = task.Result;
            Firebase.Auth.FirebaseUser newUser = (authResult != null && authResult.User != null) ? authResult.User : null;
            user = newUser;
            isLoggedIn = user != null;
            currentUserId = user != null ? user.UserId : "";
            currentUserEmail = user != null ? user.Email : "";
            currentUserName = displayName;

            if (user != null)
            {
                var profile = new UserProfile { DisplayName = displayName };
                user.UpdateUserProfileAsync(profile);
            }

            Debug.Log($"[FirebaseManager] SignUp success: {currentUserName}");
#if FIREBASE_REALTIME_DATABASE
            StartCoroutine(EnsureRealtimeDatabaseAfterAuth());
#endif
            onComplete?.Invoke(true, null);
        });
    }

    /// <summary>
    /// Sign in with username and password only (no email).
    /// onComplete(success, errorMessage).
    /// </summary>
    public void SignIn(string username, string password, Action<bool, string> onComplete)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            onComplete?.Invoke(false, "Username is required.");
            return;
        }
        if (string.IsNullOrEmpty(password))
        {
            onComplete?.Invoke(false, "Password is required.");
            return;
        }

        if (!isInitialized)
        {
            onComplete?.Invoke(false, "Firebase not initialized.");
            return;
        }

        string internalEmail = UsernameToInternalEmail(username);

        auth.SignInWithEmailAndPasswordAsync(internalEmail, password).ContinueWithOnMainThread((System.Threading.Tasks.Task<Firebase.Auth.AuthResult> task) =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string error = task.Exception != null ? task.Exception.ToString() : "Unknown error.";
                if (error.Contains("INVALID_LOGIN") || error.Contains("wrong password") || error.Contains("USER_NOT_FOUND"))
                    error = "Wrong username or password.";
                Debug.LogError($"[FirebaseManager] SignIn failed: {error}");
                onComplete?.Invoke(false, error);
                return;
            }

            Firebase.Auth.AuthResult authResult = task.Result;
            Firebase.Auth.FirebaseUser newUser = (authResult != null && authResult.User != null) ? authResult.User : null;
            user = newUser;
            isLoggedIn = user != null;
            currentUserId = user != null ? user.UserId : "";
            currentUserEmail = user != null ? user.Email : "";
            currentUserName = user != null && !string.IsNullOrEmpty(user.DisplayName) ? user.DisplayName : username.Trim();

            Debug.Log($"[FirebaseManager] SignIn success: {currentUserName}");
#if FIREBASE_REALTIME_DATABASE
            StartCoroutine(EnsureRealtimeDatabaseAfterAuth());
#endif
            onComplete?.Invoke(true, null);
        });
    }

    public void SignOut()
    {
        if (!isInitialized || auth == null) return;
        auth.SignOut();
    }

    /// <summary>
    /// Save game info JSON to Firebase Realtime Database at users/{userId}/gameInfo.
    /// Requires FIREBASE_REALTIME_DATABASE and Firebase Realtime Database SDK. Serialize your data to JSON (e.g. JsonUtility.ToJson) before calling.
    /// </summary>
    public void SaveGameInfo(string jsonData, Action<bool, string> onComplete)
    {
#if FIREBASE_REALTIME_DATABASE
        if (!TryEnsureRealtimeDatabase())
        {
            onComplete?.Invoke(false, "Realtime Database not configured. Add the Database SDK, define FIREBASE_REALTIME_DATABASE for this platform, and/or set Database Url on FirebaseManager.");
            return;
        }
        if (string.IsNullOrEmpty(currentUserId))
        {
            onComplete?.Invoke(false, "Realtime Database not ready or not signed in.");
            return;
        }
        if (string.IsNullOrEmpty(jsonData))
            jsonData = "{}";
        var databaseRef = database.RootReference.Child("users").Child(currentUserId).Child("gameInfo");
        databaseRef.SetRawJsonValueAsync(jsonData).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string err = task.Exception != null ? FormatFirebaseTaskException(task.Exception) : "Unknown error.";
                Debug.LogWarning("[FirebaseManager] SaveGameInfo failed: " + err);
                onComplete?.Invoke(false, err);
                return;
            }
            Debug.Log("[FirebaseManager] Saved gameInfo → users/" + currentUserId + "/gameInfo (Realtime Database).");
            onComplete?.Invoke(true, null);
        });
#else
        onComplete?.Invoke(false, "Realtime Database not enabled. Add Firebase Database SDK and set FIREBASE_REALTIME_DATABASE.");
#endif
    }

    /// <summary>
    /// Save final session analytics JSON to users/{userId}/lastSession (Play click through app close).
    /// </summary>
    public void SaveLastSessionStats(string jsonData, Action<bool, string> onComplete)
    {
#if FIREBASE_REALTIME_DATABASE
        if (!TryEnsureRealtimeDatabase())
        {
            onComplete?.Invoke(false, "Realtime Database not configured.");
            return;
        }
        if (string.IsNullOrEmpty(currentUserId))
        {
            onComplete?.Invoke(false, "Realtime Database not ready or not signed in.");
            return;
        }
        if (string.IsNullOrEmpty(jsonData))
            jsonData = "{}";
        var databaseRef = database.RootReference.Child("users").Child(currentUserId).Child("lastSession");
        databaseRef.SetRawJsonValueAsync(jsonData).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string err = task.Exception != null ? FormatFirebaseTaskException(task.Exception) : "Unknown error.";
                Debug.LogWarning("[FirebaseManager] SaveLastSessionStats failed: " + err);
                onComplete?.Invoke(false, err);
                return;
            }
            Debug.Log("[FirebaseManager] Saved lastSession → users/" + currentUserId + "/lastSession (Realtime Database).");
            onComplete?.Invoke(true, null);
        });
#else
        onComplete?.Invoke(false, "Realtime Database not enabled.");
#endif
    }

    /// <summary>
    /// Load game info JSON from Firebase Realtime Database (users/{userId}/gameInfo). On success, onComplete(true, jsonString). If no data, jsonString is null or empty.
    /// </summary>
    public void LoadGameInfo(Action<bool, string> onComplete)
    {
#if FIREBASE_REALTIME_DATABASE
        if (!TryEnsureRealtimeDatabase())
        {
            onComplete?.Invoke(false, null);
            return;
        }
        if (string.IsNullOrEmpty(currentUserId))
        {
            onComplete?.Invoke(false, null);
            return;
        }
        var databaseRef = database.RootReference.Child("users").Child(currentUserId).Child("gameInfo");
        databaseRef.GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string err = task.Exception != null ? FormatFirebaseTaskException(task.Exception) : "Unknown error.";
                Debug.LogWarning("[FirebaseManager] LoadGameInfo failed: " + err);
                onComplete?.Invoke(false, null);
                return;
            }
            var snapshot = task.Result;
            string json = null;
            if (snapshot != null && snapshot.Exists)
            {
                if (snapshot.Value is string s)
                    json = s;
                else if (snapshot.Value != null)
                    json = snapshot.Value.ToString();
                else
                    json = snapshot.GetRawJsonValue();
                if (!string.IsNullOrEmpty(json) && json.Length >= 2 && json[0] == '"' && json[json.Length - 1] == '"')
                    json = json.Substring(1, json.Length - 2).Replace("\\\"", "\"");
            }
            onComplete?.Invoke(true, json);
        });
#else
        onComplete?.Invoke(false, null);
#endif
    }

    /// <summary>
    /// Save a per-round record under users/{userId}/rounds/{roundNumber}.
    /// Stores data as a JSON string for easy viewing in the console.
    /// </summary>
    public void SaveRoundRecord(int roundNumber, string jsonData, Action<bool, string> onComplete)
    {
#if FIREBASE_REALTIME_DATABASE
        try
        {
            if (!TryEnsureRealtimeDatabase())
            {
                onComplete?.Invoke(false, "Realtime Database not configured. Add the Database SDK, define FIREBASE_REALTIME_DATABASE for this platform, and/or set Database Url on FirebaseManager.");
                return;
            }
            if (string.IsNullOrEmpty(currentUserId))
            {
                onComplete?.Invoke(false, "Realtime Database not ready or not signed in.");
                return;
            }
            if (roundNumber < 1 || roundNumber > RealtimeRoundRecordCount)
            {
                onComplete?.Invoke(false, $"roundNumber must be 1..{RealtimeRoundRecordCount}");
                return;
            }

            if (string.IsNullOrEmpty(jsonData))
                jsonData = "{}";

            var roundRef = database.RootReference
                .Child("users").Child(currentUserId)
                .Child("rounds").Child(roundNumber.ToString());

            roundRef.SetRawJsonValueAsync(jsonData).ContinueWithOnMainThread(task =>
            {
                if (task.IsCanceled || task.IsFaulted)
                {
                    string err = task.Exception != null ? FormatFirebaseTaskException(task.Exception) : "Unknown error.";
                    Debug.LogWarning("[FirebaseManager] SaveRoundRecord failed: " + err);
                    onComplete?.Invoke(false, err);
                    return;
                }
                Debug.Log("[FirebaseManager] Saved round " + roundNumber + " → users/" + currentUserId + "/rounds/" + roundNumber + " (Realtime Database).");
                onComplete?.Invoke(true, null);
            });
        }
        catch (Exception ex)
        {
            Debug.LogError("[FirebaseManager] SaveRoundRecord exception: " + ex);
            onComplete?.Invoke(false, ex.Message);
        }
#else
        onComplete?.Invoke(false, "Realtime Database not enabled. Add Firebase Database SDK and set FIREBASE_REALTIME_DATABASE.");
#endif
    }

    /// <summary>
    /// Pre-create the three round records for a chapter (global keys e.g. chapter 2 → rounds/4,5,6).
    /// </summary>
    public void InitializeChapterRoundRecords(int chapterIndex0Based, string round1Json, string round2Json, string round3Json, Action<bool, string> onComplete)
    {
#if FIREBASE_REALTIME_DATABASE
        try
        {
            if (!GameChapterConfig.IsValidChapterIndex(chapterIndex0Based))
            {
                onComplete?.Invoke(false, "Invalid chapter index.");
                return;
            }
            if (!TryEnsureRealtimeDatabase())
            {
                onComplete?.Invoke(false, "Realtime Database not configured. Add the Database SDK, define FIREBASE_REALTIME_DATABASE for this platform, and/or set Database Url on FirebaseManager.");
                return;
            }
            if (string.IsNullOrEmpty(currentUserId))
            {
                onComplete?.Invoke(false, "Realtime Database not ready or not signed in.");
                return;
            }

            int globalStart = GameChapterConfig.ToGlobalRoundNumber(chapterIndex0Based, 0);
            var roundsRef = database.RootReference.Child("users").Child(currentUserId).Child("rounds");
            string[] jsons =
            {
                string.IsNullOrEmpty(round1Json) ? "{}" : round1Json,
                string.IsNullOrEmpty(round2Json) ? "{}" : round2Json,
                string.IsNullOrEmpty(round3Json) ? "{}" : round3Json
            };

            WriteChapterRoundInitChain(roundsRef, globalStart, jsons, 0, onComplete);
        }
        catch (Exception ex)
        {
            Debug.LogError("[FirebaseManager] InitializeChapterRoundRecords exception: " + ex);
            onComplete?.Invoke(false, ex.Message);
        }
#else
        onComplete?.Invoke(false, "Realtime Database not enabled. Add Firebase Database SDK and set FIREBASE_REALTIME_DATABASE.");
#endif
    }

#if FIREBASE_REALTIME_DATABASE
    private void WriteChapterRoundInitChain(DatabaseReference roundsRef, int globalStartRound, string[] jsons, int index, Action<bool, string> onComplete)
    {
        if (index >= jsons.Length)
        {
            int globalEnd = globalStartRound + jsons.Length - 1;
            Debug.Log("[FirebaseManager] Initialized users/" + currentUserId + "/rounds/" + globalStartRound + ".." + globalEnd + " (Realtime Database).");
            onComplete?.Invoke(true, null);
            return;
        }

        int roundKey = globalStartRound + index;
        roundsRef.Child(roundKey.ToString()).SetRawJsonValueAsync(jsons[index]).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string err = task.Exception != null ? FormatFirebaseTaskException(task.Exception) : "Unknown error.";
                Debug.LogWarning("[FirebaseManager] InitializeChapterRoundRecords (round " + roundKey + ") failed: " + err);
                onComplete?.Invoke(false, err);
                return;
            }
            WriteChapterRoundInitChain(roundsRef, globalStartRound, jsons, index + 1, onComplete);
        });
    }
#endif

    /// <summary>Firestore map: match sequence (1, 2, …) → damage dealt on that match.</summary>
    private static Dictionary<string, object> BuildDamageToEnemyFirestoreMap(MatchSequenceDamageEntry[] entries)
    {
        var map = new Dictionary<string, object>();
        if (entries == null)
            return map;
        foreach (var entry in entries)
            map[entry.matchSequence.ToString()] = entry.damageToEnemy;
        return map;
    }

    /// <summary>Creates Firestore on first use so it does not stack with Auth/RTDB during dependency resolution.</summary>
    private FirebaseFirestore EnsureFirestoreDb()
    {
        if (db == null && FirebaseApp.DefaultInstance != null)
            db = FirebaseFirestore.DefaultInstance;
        return db;
    }

    /// <summary>
    /// Log per-round gameplay stats into a Firestore collection "gameplay_rounds".
    /// </summary>
    public void LogRoundStats(
        string legendType,
        int roundNumber,
        int chapterNumber,
        int chapterRoundNumber,
        float timeSeconds,
        int incorrectMatches,
        int surplusDamage,
        int totalDamage,
        int turnsUsed,
        int enemyHealthEnd,
        int matchedPairs,
        int maxPairsPerRound,
        bool roundWon,
        int turnsRemaining,
        int totalSurplusDamageAllRounds,
        float totalScoreAllRounds,
        int matchedCardContextWordTotal = 0,
        int matchedCardNonStopWordTotal = 0,
        int roundHelpButtonPressCount = 0,
        int turnCountAtBossDefeat = 0,
        int playerDeckClickCount = 0,
        int enemyDeckClickCount = 0,
        float roundHelpReadSeconds = 0f,
        float totalSessionPlaySeconds = 0f,
        int playerDeckClickCountSession = 0,
        int enemyDeckClickCountSession = 0,
        float roundHelpReadSecondsSession = 0f,
        MatchSequenceDamageEntry[] damageToEnemyByMatchSequence = null)
    {
        try
        {
            LogRoundStatsInternal(
                legendType, roundNumber, chapterNumber, chapterRoundNumber, timeSeconds,
                incorrectMatches, surplusDamage, totalDamage, turnsUsed, enemyHealthEnd,
                matchedPairs, maxPairsPerRound, roundWon, turnsRemaining,
                totalSurplusDamageAllRounds, totalScoreAllRounds, matchedCardContextWordTotal,
                matchedCardNonStopWordTotal, roundHelpButtonPressCount, turnCountAtBossDefeat,
                playerDeckClickCount, enemyDeckClickCount, roundHelpReadSeconds,
                totalSessionPlaySeconds, playerDeckClickCountSession, enemyDeckClickCountSession,
                roundHelpReadSecondsSession, damageToEnemyByMatchSequence);
        }
        catch (Exception ex)
        {
            Debug.LogError("[FirebaseManager] LogRoundStats failed: " + ex);
        }
    }

    private void LogRoundStatsInternal(
        string legendType,
        int roundNumber,
        int chapterNumber,
        int chapterRoundNumber,
        float timeSeconds,
        int incorrectMatches,
        int surplusDamage,
        int totalDamage,
        int turnsUsed,
        int enemyHealthEnd,
        int matchedPairs,
        int maxPairsPerRound,
        bool roundWon,
        int turnsRemaining,
        int totalSurplusDamageAllRounds,
        float totalScoreAllRounds,
        int matchedCardContextWordTotal,
        int matchedCardNonStopWordTotal,
        int roundHelpButtonPressCount,
        int turnCountAtBossDefeat,
        int playerDeckClickCount,
        int enemyDeckClickCount,
        float roundHelpReadSeconds,
        float totalSessionPlaySeconds,
        int playerDeckClickCountSession,
        int enemyDeckClickCountSession,
        float roundHelpReadSecondsSession,
        MatchSequenceDamageEntry[] damageToEnemyByMatchSequence)
    {
        if (!enableFirestoreRoundStats)
            return;

        var firestore = EnsureFirestoreDb();
        if (!isInitialized || firestore == null)
        {
            Debug.LogWarning("[FirebaseManager] LogRoundStats called but Firebase is not initialized.");
            return;
        }

        string uid = string.IsNullOrEmpty(currentUserId) ? "anonymous" : currentUserId;
        var docData = new Dictionary<string, object>
        {
            { "userId", uid },
            { "legendType", legendType },
            { "roundNumber", roundNumber },
            { "chapterNumber", chapterNumber },
            { "chapterRoundNumber", chapterRoundNumber },
            { "timeSeconds", timeSeconds },
            { "incorrectMatches", incorrectMatches },
            { "surplusDamage", surplusDamage },
            { "totalDamage", totalDamage },
            { "turnsUsed", turnsUsed },
            { "enemyHealthEnd", enemyHealthEnd },
            { "matchedPairs", matchedPairs },
            { "maxPairsPerRound", maxPairsPerRound },
            { "roundWon", roundWon },
            { "turnsRemaining", turnsRemaining },
            { "totalSurplusDamageAllRounds", totalSurplusDamageAllRounds },
            { "totalScoreAllRounds", totalScoreAllRounds },
            { "matchedCardContextWordTotal", matchedCardContextWordTotal },
            { "matchedCardNonStopWordTotal", matchedCardNonStopWordTotal },
            { "roundHelpButtonPressCount", roundHelpButtonPressCount },
            { "turnCountAtBossDefeat", turnCountAtBossDefeat },
            { "playerDeckClickCount", playerDeckClickCount },
            { "enemyDeckClickCount", enemyDeckClickCount },
            { "roundHelpReadSeconds", roundHelpReadSeconds },
            { "totalSessionPlaySeconds", totalSessionPlaySeconds },
            { "playerDeckClickCountSession", playerDeckClickCountSession },
            { "enemyDeckClickCountSession", enemyDeckClickCountSession },
            { "roundHelpReadSecondsSession", roundHelpReadSecondsSession },
            { "damageToEnemyByMatchSequence", BuildDamageToEnemyFirestoreMap(damageToEnemyByMatchSequence) },
            { "appVersion", Application.version },
            { "deviceModel", SystemInfo.deviceModel },
            { "platform", Application.platform.ToString() },
            { "createdAt", Timestamp.GetCurrentTimestamp() } // Firestore server timestamp
        };

        firestore.Collection("gameplay_rounds").AddAsync(docData).ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                string err = task.Exception != null ? FormatFirebaseTaskException(task.Exception) : "Unknown error.";
                Debug.LogError("[FirebaseManager] Failed to log round stats to Firestore: " + err);
            }
            else
            {
                Debug.Log("[FirebaseManager] Logged round stats to Firestore.");
            }
        });
    }

#else

    // ----- Stub implementations when FIREBASE_ENABLED is not defined -----

    public void SignUp(string username, string password, Action<bool, string> onComplete)
    {
        Debug.LogWarning("[FirebaseManager] SignUp called but Firebase is not enabled. Define FIREBASE_ENABLED and add Firebase SDK.");
        onComplete?.Invoke(false, "Firebase not enabled.");
    }

    public void SignIn(string username, string password, Action<bool, string> onComplete)
    {
        Debug.LogWarning("[FirebaseManager] SignIn called but Firebase is not enabled. Define FIREBASE_ENABLED and add Firebase SDK.");
        onComplete?.Invoke(false, "Firebase not enabled.");
    }

    public void SignOut()
    {
        Debug.LogWarning("[FirebaseManager] SignOut called but Firebase is not enabled.");
    }

    public void SaveGameInfo(string jsonData, Action<bool, string> onComplete)
    {
        onComplete?.Invoke(false, "Firebase not enabled.");
    }

    public void LoadGameInfo(Action<bool, string> onComplete)
    {
        onComplete?.Invoke(false, null);
    }

    public void SaveRoundRecord(int roundNumber, string jsonData, Action<bool, string> onComplete)
    {
        onComplete?.Invoke(false, "Firebase not enabled.");
    }

    public void InitializeChapterRoundRecords(int chapterIndex0Based, string round1Json, string round2Json, string round3Json, Action<bool, string> onComplete)
    {
        onComplete?.Invoke(false, "Firebase not enabled.");
    }

    public void SaveLastSessionStats(string jsonData, Action<bool, string> onComplete)
    {
        onComplete?.Invoke(false, "Firebase not enabled.");
    }

    public void LogRoundStats(
        string legendType,
        int roundNumber,
        int chapterNumber,
        int chapterRoundNumber,
        float timeSeconds,
        int incorrectMatches,
        int surplusDamage,
        int totalDamage,
        int turnsUsed,
        int enemyHealthEnd,
        int matchedPairs,
        int maxPairsPerRound,
        bool roundWon,
        int turnsRemaining,
        int totalSurplusDamageAllRounds,
        float totalScoreAllRounds,
        int matchedCardContextWordTotal = 0,
        int matchedCardNonStopWordTotal = 0,
        int roundHelpButtonPressCount = 0,
        int turnCountAtBossDefeat = 0,
        int playerDeckClickCount = 0,
        int enemyDeckClickCount = 0,
        float roundHelpReadSeconds = 0f,
        float totalSessionPlaySeconds = 0f,
        int playerDeckClickCountSession = 0,
        int enemyDeckClickCountSession = 0,
        float roundHelpReadSecondsSession = 0f,
        MatchSequenceDamageEntry[] damageToEnemyByMatchSequence = null)
    {
        Debug.Log($"[FirebaseManager][Stub] Round stats: userId=anonymous legend={legendType} round={roundNumber} chapter={chapterNumber} chRound={chapterRoundNumber} time={timeSeconds:F1}s incorrect={incorrectMatches} surplus={surplusDamage} total={totalDamage} turns={turnsUsed} enemyHealthEnd={enemyHealthEnd} matchedPairs={matchedPairs} maxPairs={maxPairsPerRound} roundWon={roundWon} turnsRemaining={turnsRemaining} totalSurplusAllRounds={totalSurplusDamageAllRounds} totalScoreAllRounds={totalScoreAllRounds} contextWords={matchedCardContextWordTotal} nonStopWords={matchedCardNonStopWordTotal} helpPresses={roundHelpButtonPressCount} turnsAtBossDefeat={turnCountAtBossDefeat} playerClicks={playerDeckClickCount} enemyClicks={enemyDeckClickCount} helpReadSec={roundHelpReadSeconds:F1} sessionSec={totalSessionPlaySeconds:F1}");
    }

#endif
}

