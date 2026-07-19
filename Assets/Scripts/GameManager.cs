using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;

/// <summary>Saved to Firebase Realtime Database at users/{userId}/gameInfo. Matches the kind of data we log to Firestore so you see full game/round state in the console.</summary>
[Serializable]
public class GameSaveData
{
    // Progress & identity
    /// <summary>0-based round within the selected chapter (0..2).</summary>
    public int currentRoundIndex;
    /// <summary>0-based chapter (0 = Chapter 1 .. 3 = Chapter 4).</summary>
    public int selectedChapterIndex;
    /// <summary>1-based global battle index across all chapters (1..12).</summary>
    public int globalRoundNumber;
    public string selectedClass;
    public string lastSavedAt;

    // Cumulative / total
    public int totalSurplusDamage;
    public float totalFinalScore;

    // Current round stats (same concepts as LogRoundStats)
    public float timeSeconds;           // Time spent in current round so far
    public int turnsUsed;               // Turn count this round
    public int turnsRemaining;          // maxTurnsPerRound - turnsUsed
    public int incorrectMatches;        // Failed match attempts this round
    public int currentRoundTotalDamage;
    public int currentRoundSurplusDamage;
    public int enemyHealth;            // Enemy health left this round
    public int matchedPairs;            // Correct pairs this round
    public int maxPairsPerRound;        // 5
    public bool roundWon;               // Enemy dead and pairs met this round

    // Settings (for reference)
    public int maxTurnsPerRound;
    public int enemyHealthPerRound;

    /// <summary>Sum of description word counts (excluding stat-like tokens) for cards in successful matches this round.</summary>
    public int matchedCardContextWordTotal;
    /// <summary>Sum of non-stop-word counts from those descriptions for successful matches this round.</summary>
    public int matchedCardNonStopWordTotal;

    /// <summary>How many times the in-round help button was opened this round.</summary>
    public int roundHelpButtonPressCount;

    /// <summary>Seconds the in-round help panel was open this round (cumulative across opens).</summary>
    public float roundHelpReadSeconds;

    /// <summary>Player-side (SET A) card clicks this round.</summary>
    public int playerDeckClickCount;

    /// <summary>Enemy-side (SET B) card clicks this round.</summary>
    public int enemyDeckClickCount;

    /// <summary>Turn count on the match that reduced boss health to 0 (overkill). 0 if boss not defeated yet.</summary>
    public int turnCountAtBossDefeat;

    /// <summary>Per round (index 0 = round 1): failed attempts this session before a win on that round.</summary>
    public int[] roundLossCountsByRound;

    // Session analytics (from Play click until app close)
    public float totalSessionPlaySeconds;
    public int playerDeckClickCountSession;
    public int enemyDeckClickCountSession;
    public float roundHelpReadSecondsSession;
}

/// <summary>Stored under users/{userId}/rounds/{roundNumber} in Realtime Database.</summary>
[Serializable]
public class RoundSaveData
{
    /// <summary>Global battle number (1..12).</summary>
    public int roundNumber;
    /// <summary>Chapter number (1..4).</summary>
    public int chapterNumber;
    /// <summary>Round within chapter (1..3).</summary>
    public int chapterRoundNumber;
    public string legendType;
    public string status; // pending, in_progress, completed

    public float timeSeconds;
    public int incorrectMatches;
    public int surplusDamage;
    public int totalDamage;
    public int turnsUsed;
    public int enemyHealthEnd;
    public int matchedPairs;
    public int maxPairsPerRound;
    public bool roundWon;
    public int turnsRemaining;

    public int totalSurplusDamageAllRounds;
    public float totalScoreAllRounds;

    public string lastSavedAt;

    public int matchedCardContextWordTotal;
    public int matchedCardNonStopWordTotal;

    /// <summary>Chronological order of correct matches: each value is the pair&apos;s <c>matchID</c> (1-based pair index from card data).</summary>
    public int[] correctMatchPairOrder;

    /// <summary>Seconds between consecutive correct matches, in the same chronological order as <see cref="correctMatchPairOrder"/> (length = max(0, order.Length - 1)).</summary>
    public float[] secondsBetweenCorrectMatches;

    /// <summary>Per pair: player (SET A) card description total word count. Sorted by <c>matchPairNumber</c> for stable JSON.</summary>
    public MatchPairTotalWordsEntry[] playerSideTotalWordsByMatchPair;

    /// <summary>Per pair: enemy (SET B) card description total word count.</summary>
    public MatchPairTotalWordsEntry[] enemySideTotalWordsByMatchPair;

    /// <summary>Per pair: player (SET A) card description stop-word count.</summary>
    public MatchPairStopWordsEntry[] playerSideStopWordsByMatchPair;

    /// <summary>Per pair: enemy (SET B) card description stop-word count.</summary>
    public MatchPairStopWordsEntry[] enemySideStopWordsByMatchPair;

    /// <summary>How many times this round was lost (out of turns) this session; included when round is completed.</summary>
    public int totalRoundLosses;

    /// <summary>Same as <see cref="totalRoundLosses"/> for this session (each failed attempt before a successful completion).</summary>
    public int roundRetryCount;

    /// <summary>How many times the in-round help button was opened during this round.</summary>
    public int roundHelpButtonPressCount;

    /// <summary>Seconds the in-round help panel was open during this round.</summary>
    public float roundHelpReadSeconds;

    /// <summary>Player-side (SET A) card clicks this round.</summary>
    public int playerDeckClickCount;

    /// <summary>Enemy-side (SET B) card clicks this round.</summary>
    public int enemyDeckClickCount;

    /// <summary>Turn count when damage first exceeded remaining boss health (boss defeated). 0 if boss was not defeated.</summary>
    public int turnCountAtBossDefeat;

    /// <summary>Damage dealt to the enemy per correct match, in order (e.g. match 1 → 45, match 2 → 40).</summary>
    public MatchSequenceDamageEntry[] damageToEnemyByMatchSequence;
}

/// <summary>Final session snapshot at users/{userId}/lastSession in Realtime Database.</summary>
[Serializable]
public class GameSessionStats
{
    public float totalSessionPlaySeconds;
    public int playerDeckClickCount;
    public int enemyDeckClickCount;
    public float roundHelpReadSeconds;
    public string sessionEndedAt;
}

/// <summary>Serializable map entry for JsonUtility / RTDB (replaces Dictionary&lt;int,int&gt;).</summary>
[Serializable]
public class MatchPairTotalWordsEntry
{
    public int matchPairNumber;
    public int totalWords;
}

/// <summary>Serializable map entry for stop-word counts per match pair.</summary>
[Serializable]
public class MatchPairStopWordsEntry
{
    public int matchPairNumber;
    public int stopWords;
}

/// <summary>Damage to enemy on one correct match (sequence 1, 2, 3… in chronological order).</summary>
[Serializable]
public class MatchSequenceDamageEntry
{
    public int matchSequence;
    public int damageToEnemy;
}

/// <summary>
/// Central game manager that controls rounds, matching, and damage calculation.
/// Handles the complete game flow across multiple rounds.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("Chapter content (recommended)")]
    [Tooltip("One asset per chapter (size 4). Each chapter has 3 Round Data assets with unique cards.")]
    [SerializeField] private List<ChapterData> chapterDataList = new List<ChapterData>();

    [Header("Legacy round list (fallback)")]
    [Tooltip("Used only if Chapter Data List is empty or missing an entry. Prefer chapterDataList for per-chapter content.")]
    [SerializeField] private List<RoundData> roundDataList = new List<RoundData>();
    
    [Header("UI References")]
    [SerializeField] private Transform setAContainer; // Left side container
    [SerializeField] private Transform setBContainer; // Right side container
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private GameObject infoPanel; // Info Panel container (hides/shows with game)
    
    [Header("Card Info Display Boxes")]
    [Tooltip("Larger text box showing selected card info for player side (SET A).")]
    [SerializeField] private TextMeshProUGUI playerSideCardInfoText;
    [Tooltip("Larger text box showing selected card info for enemy side (SET B).")]
    [SerializeField] private TextMeshProUGUI enemySideCardInfoText;
    [Tooltip("Optional: Parent panel for player-side info box. Hidden when game UI is hidden.")]
    [SerializeField] private GameObject playerSideCardInfoBox;
    [Tooltip("Optional: Parent panel for enemy-side info box. Hidden when game UI is hidden.")]
    [SerializeField] private GameObject enemySideCardInfoBox;
    [Tooltip("Chapter display name from Chapter Data (e.g. WhisperWood). Style from Chapter Data color/font.")]
    [SerializeField] private TextMeshProUGUI chapterTitleText;
    [Tooltip("e.g. \"CHAPTER 2\" — updated from selected chapter (Info Panel → ChapterNumber).")]
    [SerializeField] private TextMeshProUGUI chapterNumberText;
    [Tooltip("Value only — label in Unity e.g. \"Wave \" … \"/3\". Code sets e.g. 1/3.")]
    [SerializeField] private TextMeshProUGUI roundNumberText;
    [Tooltip("Value only — label in Unity e.g. \"Corruption \". Code sets current corruption.")]
    [SerializeField] private TextMeshProUGUI enemyHealthText;
    [Tooltip("Value only — label in Unity e.g. \"Mana \". Code sets remaining mana.")]
    [SerializeField] private TextMeshProUGUI turnCountText;
    [SerializeField] private GameObject gameWinPanel;
    [SerializeField] private GameObject gameLosePanel;
    [Header("Round loss — Rewrite the codex (optional)")]
    [Tooltip("If set, out-of-turns loss shows this panel instead of GameLosePanel. Button restarts only the current round.")]
    [SerializeField] private GameObject roundLostCodexPanel;
    [Tooltip("Optional; if null, a child named RewriteCodexButton under the panel is used.")]
    [SerializeField] private Button rewriteCodexButton;
    [SerializeField] private TextMeshProUGUI finalDamageText;
    [SerializeField] private GameObject roundResultsPanel;
    [SerializeField] private TextMeshProUGUI roundResultsTitleText;
    [SerializeField] private TextMeshProUGUI roundResultsTurnsText;
    [SerializeField] private TextMeshProUGUI roundResultsSurplusDamageText;
    [SerializeField] private Button nextRoundButton;
    [Tooltip("Button to confirm pairing the selected SET A and SET B cards. Prevents accidental match on card read.")]
    [SerializeField] private Button confirmPairButton;

    private const int RoundHelpPageCount = 4; // Max slots in Inspector array; only assigned pages are used.

    [Header("Gameplay Help (optional)")]
    [Tooltip("Visible during all 3 rounds while the game UI is shown.")]
    [SerializeField] private Button roundHelpButton;
    [SerializeField] private GameObject roundHelpPanel;
    [SerializeField] private Button roundHelpCloseButton;
    [Tooltip("Assign exactly 4 page roots. Put a TextMeshPro (or layout) inside each page. Index 0 = first screen.")]
    [SerializeField] private GameObject[] roundHelpPages = new GameObject[RoundHelpPageCount];
    [SerializeField] private Button roundHelpPrevButton;
    [SerializeField] private Button roundHelpNextButton;
    [Tooltip("Optional legacy single TMP if you do not use the 4 pages array.")]
    [SerializeField] private TextMeshProUGUI roundHelpText;

    [SerializeField] private GameObject gameBackgroundImage; // Background image for gameplay
    [Tooltip("Used when the selected Chapter Data has no Chapter Background Sprite assigned.")]
    [SerializeField] private Sprite defaultGameplayBackgroundSprite;
    [SerializeField] private ComicPanelManager comicPanelManager; // Comic panel manager
    
    [Header("Info Panel Progress Bars")]
    [Tooltip("Image component for round progress bar fill. Should have Image Type set to Filled.")]
    [SerializeField] private UnityEngine.UI.Image roundProgressBarFill;
    [Tooltip("Image component for enemy health bar fill. Should have Image Type set to Filled.")]
    [SerializeField] private UnityEngine.UI.Image enemyHealthBarFill;
    [Tooltip("Image component for turn count bar fill. Should have Image Type set to Filled.")]
    [SerializeField] private UnityEngine.UI.Image turnCountBarFill;
    
    [Header("Profile Images")]
    [Tooltip("Circular profile image for the player/user. Should be masked to appear circular.")]
    [SerializeField] private UnityEngine.UI.Image userProfileImage;
    [Tooltip("Circular profile image for the enemy. Should be masked to appear circular.")]
    [SerializeField] private UnityEngine.UI.Image enemyProfileImage;
    
    [Header("Profile Borders")]
    [Tooltip("Circular border frame for the user profile. Only shows during rounds, not in menus.")]
    [SerializeField] private GameObject userProfileBorder;
    [Tooltip("Circular border frame for the enemy profile. Only shows during rounds, not in menus.")]
    [SerializeField] private GameObject enemyProfileBorder;
    
    [Header("Comic Backgrounds")]
    [Tooltip("Background sprite for comic page before character/class selection (intro).")]
    [SerializeField] private Sprite comicBackgroundBeforeClassSelection;
    [Tooltip("Background sprite for comic page after chapter selection, before legend/class selection.")]
    [SerializeField] private Sprite comicBackgroundAfterChapterSelection;
    [Tooltip("Chapter 1 only: comic after legend selection, before round 1 (Chapter1_RoundBefore folder).")]
    [FormerlySerializedAs("comicBackgroundAfterClassSelection")]
    [SerializeField] private Sprite comicBackgroundChapter1RoundBefore;
    [Tooltip("Panel sprites for comic after chapter selection. Order: Panel0–Panel5. Leave empty to keep prefab panels.")]
    [SerializeField] private Sprite[] comicAfterChapterPanels = new Sprite[6];
    [Tooltip("Panel sizes for comic after chapter selection (optional). Order: Panel0–Panel5. X=width, Y=height. Use (0,0) to keep layout default.")]
    [SerializeField] private Vector2[] comicAfterChapterPanelSizes = new Vector2[6];
    [Tooltip("Chapter 1 only: panel sprites for Chapter1_RoundBefore comic. Order: Panel0–Panel5.")]
    [FormerlySerializedAs("comicChapter2Panels")]
    [SerializeField] private Sprite[] comicChapter1RoundBeforePanels = new Sprite[6];
    [Tooltip("Chapter 1 only: panel sizes for Chapter1_RoundBefore (optional).")]
    [FormerlySerializedAs("comicChapter2PanelSizes")]
    [SerializeField] private Vector2[] comicChapter1RoundBeforePanelSizes = new Vector2[6];
    [Tooltip("Chapter 1 only: comic after all 3 waves are cleared.")]
    [SerializeField] private Sprite comicBackgroundChapter1Complete;
    [Tooltip("Chapter 1 only: panel sprites for Chapter1_Complete comic. Order: Panel0–Panel5.")]
    [SerializeField] private Sprite[] comicChapter1CompletePanels = new Sprite[6];
    [Tooltip("Chapter 1 only: panel sizes for Chapter1_Complete (optional).")]
    [SerializeField] private Vector2[] comicChapter1CompletePanelSizes = new Vector2[6];
    [Tooltip("Background sprite for comic page after Round 1.")]
    [SerializeField] private Sprite comicBackgroundAfterRound1;
    [Tooltip("Background sprite for comic page after Round 2.")]
    [SerializeField] private Sprite comicBackgroundAfterRound2;
    [Tooltip("Background sprite for comic page after Round 3.")]
    [SerializeField] private Sprite comicBackgroundAfterRound3;
    [Tooltip("Background sprite for comic page after Round 4.")]
    [SerializeField] private Sprite comicBackgroundAfterRound4;

    [Header("Chapter 2 Comics — before round / after round")]
    [SerializeField] private ChapterRoundComicData comicChapter2 = new ChapterRoundComicData();
    [Header("Chapter 3 Comics — before round / after round")]
    [SerializeField] private ChapterRoundComicData comicChapter3 = new ChapterRoundComicData();
    [Header("Chapter 4 Comics — before round / after round")]
    [SerializeField] private ChapterRoundComicData comicChapter4 = new ChapterRoundComicData();

    [Header("Game complete (Chapter 4 only — 2nd comic after chapter outro; button End)")]
    [Tooltip("Final comic of the entire game. Shown after Chapter 4 after-round comic (Next). Falls back to Comic Background After Round 4 if unset.")]
    [SerializeField] private Sprite comicBackgroundGameComplete;
    [Tooltip("Panel sprites for the game-complete comic. Order: Panel0–Panel5.")]
    [SerializeField] private Sprite[] comicGameCompletePanels = new Sprite[6];
    [Tooltip("Optional panel sizes for game-complete comic.")]
    [SerializeField] private Vector2[] comicGameCompletePanelSizes = new Vector2[6];
    
    [Header("Class Profile Sprites")]
    [Tooltip("Profile sprite for Elves class. Will be displayed when Elves is selected.")]
    [SerializeField] private Sprite elvesProfileSprite;
    [Tooltip("Profile sprite for Orcs class. Will be displayed when Orcs is selected.")]
    [SerializeField] private Sprite orcsProfileSprite;
    [Tooltip("Profile sprite for Dwarfs class. Will be displayed when Dwarfs is selected.")]
    [SerializeField] private Sprite dwarfsProfileSprite;
    [Tooltip("Profile sprite for Humans class. Will be displayed when Humans is selected.")]
    [SerializeField] private Sprite humansProfileSprite;
    [Tooltip("Enemy profile photo. Assign here to show the enemy portrait during rounds. Optional if you set it on the Enemy Profile Image in the scene.")]
    [SerializeField] private Sprite enemyProfileSprite;
    
    [Header("Match Effects")]
    [Tooltip("Effect prefab to spawn when cards match correctly. Spawns over both matched cards.")]
    [SerializeField] private GameObject matchEffectPrefab;
    
    [Header("Game Settings")]
    [Tooltip("Fallback mana per wave if chapter data is missing. Overridden by Chapter Data manaMax.")]
    [SerializeField] private int maxTurnsPerRound = 10;
    [Tooltip("Fallback corruption per wave if chapter data is missing. Overridden by Chapter Data corruptionMax.")]
    [SerializeField] private int enemyHealthPerRound = 100;
    
    // Game state
    private int currentRoundIndex = 0;
    private int enemyHealth = 100; // Current enemy health for this round
    private int turnCount = 0; // Number of card pairing attempts (both correct and incorrect)
    private int totalSurplusDamage = 0; // Total surplus damage across all rounds
    private int currentRoundSurplusDamage = 0; // Surplus = total damage - enemy health (overkill)
    private int currentRoundTotalDamage = 0; // Total damage dealt by the player this round (round damage)
    private PlayerClass selectedPlayerClass; // Selected player class from menu
    private int selectedChapterIndex; // 0-based chapter (Chapter 1 = 0)
    
    private List<CardUI> setACards = new List<CardUI>();
    private List<CardUI> setBCards = new List<CardUI>();
    private CardUI selectedSetBCard = null; // Selected SET B card (revealed)
    private CardUI selectedSetACard = null; // Selected SET A card (for display / match attempt)
    private HashSet<int> matchedSetBCards = new HashSet<int>(); // Track which SET B cards are matched
    private int matchedPairsCount = 0;
    
    private float currentRoundFinalScore = 0; // Final score for current round (surplus damage × turns remaining)
    private float totalFinalScore = 0; // Total final score across all rounds
    private bool _isCompletingRound = false; // Prevent round results from being shown twice

    // Analytics tracking
    private float roundStartTime = 0f;          // Time.time when the current round started
    private int incorrectMatchesThisRound = 0;  // Count of failed match attempts in this round
    private int roundHelpButtonPressCount = 0;
    private int turnCountAtBossDefeat = 0; // Set on the turn that deals lethal/overkill damage; 0 if not defeated
    private int currentRoundMatchedContextWordTotal = 0;   // Sum of context word counts (matched cards, description only)
    private int currentRoundMatchedNonStopWordTotal = 0;   // Sum of non-stop-word counts for those descriptions

    // Per-round RTDB: match order, gaps between correct matches, per-pair word stats (cleared in StartRound)
    private readonly List<int> _correctMatchPairOrderChrono = new List<int>(MaxPairsPerRound);
    private readonly List<float> _secondsBetweenCorrectMatchesChrono = new List<float>(MaxPairsPerRound);
    private readonly List<MatchPairTotalWordsEntry> _playerSideTotalWordsByMatchPair = new List<MatchPairTotalWordsEntry>(MaxPairsPerRound);
    private readonly List<MatchPairTotalWordsEntry> _enemySideTotalWordsByMatchPair = new List<MatchPairTotalWordsEntry>(MaxPairsPerRound);
    private readonly List<MatchPairStopWordsEntry> _playerSideStopWordsByMatchPair = new List<MatchPairStopWordsEntry>(MaxPairsPerRound);
    private readonly List<MatchPairStopWordsEntry> _enemySideStopWordsByMatchPair = new List<MatchPairStopWordsEntry>(MaxPairsPerRound);
    private readonly List<MatchSequenceDamageEntry> _damageToEnemyByMatchSequence = new List<MatchSequenceDamageEntry>(MaxPairsPerRound);
    private float _timeAtLastCorrectMatch = -1f;
    private bool _awaitingCodexRewrite;

    private const int RoundsPerChapterSession = GameChapterConfig.RoundsPerChapter;
    private const int MaxPairsPerRound = 5;

    /// <summary>Per chapter-round index: losses this session before a win; reset on new game.</summary>
    private readonly int[] _roundLossCountByRound = new int[RoundsPerChapterSession];

    private int GetGlobalRoundNumber(int chapterRoundIndex0Based = -1)
    {
        int r = chapterRoundIndex0Based >= 0 ? chapterRoundIndex0Based : currentRoundIndex;
        return GameChapterConfig.ToGlobalRoundNumber(selectedChapterIndex, r);
    }
    
    private int roundHelpPageIndex = 0;

    // Session analytics (Play click → app close)
    private bool _playSessionStarted;
    private float _sessionPlaySegmentStart = -1f;
    private float _sessionPlaySecondsAccumulated;
    private float _roundHelpOpenUnscaledTime = -1f;
    private float _roundHelpReadSecondsThisRound;
    private float _roundHelpReadSecondsSession;
    private int _playerDeckClickCountThisRound;
    private int _enemyDeckClickCountThisRound;
    private int _playerDeckClickCountSession;
    private int _enemyDeckClickCountSession;
    
    private void Start()
    {
        // Validate round data but don't start game automatically (menu will handle that)
        if (!HasAnyChapterOrLegacyRoundData())
        {
            Debug.LogError("GameManager: Assign Chapter Data List (4 chapters) or legacy Round Data List (3 rounds).");
            return;
        }

        if (chapterDataList.Count > 0 && chapterDataList.Count < GameChapterConfig.ChapterCount)
            Debug.LogWarning($"GameManager: Chapter Data List has {chapterDataList.Count} entries; expected {GameChapterConfig.ChapterCount}.");
        
        // Hide game UI elements initially (menu will show first)
        HideGameUI();
        
        // Ensure card info text stays inside its boxes (wrap + clip/ellipsis)
        ConfigureCardInfoTextForOverflow();
        
        if (confirmPairButton != null)
            confirmPairButton.onClick.AddListener(OnConfirmPairClicked);

        if (rewriteCodexButton == null && roundLostCodexPanel != null)
        {
            var t = roundLostCodexPanel.transform.Find("RewriteCodexButton");
            if (t != null)
                rewriteCodexButton = t.GetComponent<Button>();
        }
        if (rewriteCodexButton != null)
            rewriteCodexButton.onClick.AddListener(OnRewriteCodexClicked);
        else if (roundLostCodexPanel != null)
            Debug.LogWarning("[GameManager] Round Lost Codex panel is set but no RewriteCodexButton found. Add a Button named RewriteCodexButton under the panel or assign rewriteCodexButton in the Inspector.");

        if (roundHelpPanel != null)
            roundHelpPanel.SetActive(false);
        if (roundHelpButton != null)
            roundHelpButton.onClick.AddListener(() => ShowRoundHelp());
        if (roundHelpCloseButton != null)
            roundHelpCloseButton.onClick.AddListener(() => HideRoundHelp());
        if (roundHelpPrevButton != null)
            roundHelpPrevButton.onClick.AddListener(OnRoundHelpPrevClicked);
        if (roundHelpNextButton != null)
            roundHelpNextButton.onClick.AddListener(OnRoundHelpNextClicked);

        Application.quitting += OnApplicationQuitting;
    }

    private void OnDestroy()
    {
        Application.quitting -= OnApplicationQuitting;
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
            FlushSessionPlayTimeSegment();
        else if (_playSessionStarted)
            _sessionPlaySegmentStart = Time.realtimeSinceStartup;
    }

    private void OnApplicationQuitting()
    {
        FinalizeSessionAnalytics(flushToFirebase: true);
    }

    /// <summary>Call when the player clicks Play on the main menu (starts session timer).</summary>
    public void BeginPlaySession()
    {
        if (_playSessionStarted)
            return;
        _playSessionStarted = true;
        _sessionPlaySegmentStart = Time.realtimeSinceStartup;
    }
    
    /// <summary>
    /// Configure PlayerSideCardInfoText and EnemySideCardInfoText so text wraps and stays inside the box.
    /// </summary>
    private void ConfigureCardInfoTextForOverflow()
    {
        // Use Overflow so full card text (element, ATK, description) is shown; word wrap keeps it in width.
        // If text is tall, make the info box taller in Unity or add a Scroll Rect.
        if (playerSideCardInfoText != null)
        {
            playerSideCardInfoText.enableWordWrapping = true;
            playerSideCardInfoText.overflowMode = TextOverflowModes.Overflow;
        }
        if (enemySideCardInfoText != null)
        {
            enemySideCardInfoText.enableWordWrapping = true;
            enemySideCardInfoText.overflowMode = TextOverflowModes.Overflow;
        }
    }
    
    /// <summary>
    /// Start the game with the selected player class.
    /// Called by MainMenuManager after class selection.
    /// </summary>
    public void StartGame(PlayerClass playerClass, int chapterIndex0Based = 0)
    {
        if (!GameChapterConfig.IsValidChapterIndex(chapterIndex0Based))
        {
            Debug.LogError($"GameManager: Invalid chapter index {chapterIndex0Based}.");
            return;
        }

        selectedChapterIndex = chapterIndex0Based;
        selectedPlayerClass = playerClass;
        Debug.Log($"[GameManager] StartGame — Chapter {selectedChapterIndex + 1}, class: {playerClass}");
        _awaitingCodexRewrite = false;
        for (int i = 0; i < _roundLossCountByRound.Length; i++)
            _roundLossCountByRound[i] = 0;

        ApplyChapterPresentation();
        
        // Show game UI elements
        ShowGameUI();
        
        // Update user profile image based on selected class
        UpdateUserProfileImage();
        
        // Start the first round
        StartRound(0);
        Debug.Log("[GameManager] StartGame complete — round 1 should be active.");
#if FIREBASE_ENABLED && FIREBASE_REALTIME_DATABASE
        StartCoroutine(DeferredInitialFirebaseSyncAfterGameplayStart());
#endif
    }
    
    /// <summary>
    /// Save current game state to Firebase Realtime Database at users/{userId}/gameInfo.
    /// Requires FIREBASE_REALTIME_DATABASE and Realtime Database SDK. No-op if FirebaseManager is missing or user not signed in.
    /// </summary>
    private void SaveGameStateToFirebase()
    {
        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsLoggedIn)
            return;
        float roundTime = Mathf.Max(0f, Time.time - roundStartTime);
        bool won = enemyHealth <= 0 && matchedPairsCount >= MaxPairsPerRound;
        var lossByRound = new int[RoundsPerChapterSession];
        for (int i = 0; i < RoundsPerChapterSession; i++)
            lossByRound[i] = _roundLossCountByRound[i];

        var data = new GameSaveData
        {
            currentRoundIndex = currentRoundIndex,
            selectedChapterIndex = selectedChapterIndex,
            globalRoundNumber = GetGlobalRoundNumber(),
            selectedClass = selectedPlayerClass.ToString(),
            lastSavedAt = DateTime.UtcNow.ToString("o"),
            totalSurplusDamage = totalSurplusDamage,
            totalFinalScore = totalFinalScore,
            timeSeconds = roundTime,
            turnsUsed = turnCount,
            turnsRemaining = Mathf.Max(0, maxTurnsPerRound - turnCount),
            incorrectMatches = incorrectMatchesThisRound,
            currentRoundTotalDamage = currentRoundTotalDamage,
            currentRoundSurplusDamage = currentRoundSurplusDamage,
            enemyHealth = enemyHealth,
            matchedPairs = matchedPairsCount,
            maxPairsPerRound = MaxPairsPerRound,
            roundWon = won,
            maxTurnsPerRound = maxTurnsPerRound,
            enemyHealthPerRound = enemyHealthPerRound,
            matchedCardContextWordTotal = currentRoundMatchedContextWordTotal,
            matchedCardNonStopWordTotal = currentRoundMatchedNonStopWordTotal,
            roundHelpButtonPressCount = roundHelpButtonPressCount,
            roundHelpReadSeconds = _roundHelpReadSecondsThisRound,
            playerDeckClickCount = _playerDeckClickCountThisRound,
            enemyDeckClickCount = _enemyDeckClickCountThisRound,
            turnCountAtBossDefeat = turnCountAtBossDefeat,
            roundLossCountsByRound = lossByRound,
            totalSessionPlaySeconds = GetTotalSessionPlaySeconds(),
            playerDeckClickCountSession = _playerDeckClickCountSession,
            enemyDeckClickCountSession = _enemyDeckClickCountSession,
            roundHelpReadSecondsSession = _roundHelpReadSecondsSession
        };
        string json = JsonUtility.ToJson(data);
        FirebaseManager.Instance.SaveGameInfo(json, (success, error) =>
        {
            if (!success && !string.IsNullOrEmpty(error))
                Debug.LogWarning("[GameManager] SaveGameInfo failed: " + error);
            else if (success)
                Debug.Log("[GameManager] Realtime DB: gameInfo saved (see Firebase Console → users → gameInfo).");
        });
    }

    private RoundSaveData BuildRoundSaveData(int chapterRoundIndex0Based, string status)
    {
        int globalRoundNumber = GameChapterConfig.ToGlobalRoundNumber(selectedChapterIndex, chapterRoundIndex0Based);
        int chapterNumber = GameChapterConfig.ToChapterNumber1Based(selectedChapterIndex);
        int chapterRoundNumber = GameChapterConfig.ToChapterRoundNumber1Based(chapterRoundIndex0Based);
        float roundTimeSeconds = Mathf.Max(0f, Time.time - roundStartTime);
        int turnsRemaining = Mathf.Max(0, maxTurnsPerRound - turnCount);
        bool roundWon = enemyHealth <= 0 && matchedPairsCount >= MaxPairsPerRound;
        int lossSlot = Mathf.Clamp(chapterRoundIndex0Based, 0, RoundsPerChapterSession - 1);
        int lossAndRetry = _roundLossCountByRound[lossSlot];

        // For not-started rounds, keep everything at 0/default.
        if (status == "pending")
        {
            return new RoundSaveData
            {
                roundNumber = globalRoundNumber,
                chapterNumber = chapterNumber,
                chapterRoundNumber = chapterRoundNumber,
                legendType = selectedPlayerClass.ToString(),
                status = "pending",
                maxPairsPerRound = MaxPairsPerRound,
                lastSavedAt = DateTime.UtcNow.ToString("o"),
                totalRoundLosses = lossAndRetry,
                roundRetryCount = lossAndRetry,
                correctMatchPairOrder = Array.Empty<int>(),
                secondsBetweenCorrectMatches = Array.Empty<float>(),
                playerSideTotalWordsByMatchPair = Array.Empty<MatchPairTotalWordsEntry>(),
                enemySideTotalWordsByMatchPair = Array.Empty<MatchPairTotalWordsEntry>(),
                playerSideStopWordsByMatchPair = Array.Empty<MatchPairStopWordsEntry>(),
                enemySideStopWordsByMatchPair = Array.Empty<MatchPairStopWordsEntry>(),
                damageToEnemyByMatchSequence = Array.Empty<MatchSequenceDamageEntry>()
            };
        }

        return new RoundSaveData
        {
            roundNumber = globalRoundNumber,
            chapterNumber = chapterNumber,
            chapterRoundNumber = chapterRoundNumber,
            legendType = selectedPlayerClass.ToString(),
            status = status,
            timeSeconds = roundTimeSeconds,
            incorrectMatches = incorrectMatchesThisRound,
            surplusDamage = currentRoundSurplusDamage,
            totalDamage = currentRoundTotalDamage,
            turnsUsed = turnCount,
            enemyHealthEnd = enemyHealth,
            matchedPairs = matchedPairsCount,
            maxPairsPerRound = MaxPairsPerRound,
            roundWon = roundWon,
            turnsRemaining = turnsRemaining,
            totalSurplusDamageAllRounds = totalSurplusDamage,
            totalScoreAllRounds = totalFinalScore,
            lastSavedAt = DateTime.UtcNow.ToString("o"),
            matchedCardContextWordTotal = currentRoundMatchedContextWordTotal,
            matchedCardNonStopWordTotal = currentRoundMatchedNonStopWordTotal,
            totalRoundLosses = lossAndRetry,
            roundRetryCount = lossAndRetry,
            correctMatchPairOrder = _correctMatchPairOrderChrono.Count > 0
                ? _correctMatchPairOrderChrono.ToArray()
                : Array.Empty<int>(),
            secondsBetweenCorrectMatches = _secondsBetweenCorrectMatchesChrono.Count > 0
                ? _secondsBetweenCorrectMatchesChrono.ToArray()
                : Array.Empty<float>(),
            playerSideTotalWordsByMatchPair = SortedCopyTotalWords(_playerSideTotalWordsByMatchPair),
            enemySideTotalWordsByMatchPair = SortedCopyTotalWords(_enemySideTotalWordsByMatchPair),
            playerSideStopWordsByMatchPair = SortedCopyStopWords(_playerSideStopWordsByMatchPair),
            enemySideStopWordsByMatchPair = SortedCopyStopWords(_enemySideStopWordsByMatchPair),
            roundHelpButtonPressCount = roundHelpButtonPressCount,
            roundHelpReadSeconds = _roundHelpReadSecondsThisRound,
            playerDeckClickCount = _playerDeckClickCountThisRound,
            enemyDeckClickCount = _enemyDeckClickCountThisRound,
            turnCountAtBossDefeat = turnCountAtBossDefeat,
            damageToEnemyByMatchSequence = SortedCopyDamageToEnemy(_damageToEnemyByMatchSequence)
        };
    }

    private static MatchSequenceDamageEntry[] SortedCopyDamageToEnemy(List<MatchSequenceDamageEntry> source)
    {
        if (source == null || source.Count == 0)
            return Array.Empty<MatchSequenceDamageEntry>();
        var copy = new List<MatchSequenceDamageEntry>(source);
        copy.Sort((a, b) => a.matchSequence.CompareTo(b.matchSequence));
        return copy.ToArray();
    }

    private void ResetRoundAnalyticsCounters()
    {
        _playerDeckClickCountThisRound = 0;
        _enemyDeckClickCountThisRound = 0;
        _roundHelpReadSecondsThisRound = 0;
    }

    private void RegisterPlayerDeckClick()
    {
        _playerDeckClickCountThisRound++;
        _playerDeckClickCountSession++;
    }

    private void RegisterEnemyDeckClick()
    {
        _enemyDeckClickCountThisRound++;
        _enemyDeckClickCountSession++;
    }

    private void FlushSessionPlayTimeSegment()
    {
        if (!_playSessionStarted || _sessionPlaySegmentStart < 0f)
            return;
        _sessionPlaySecondsAccumulated += Mathf.Max(0f, Time.realtimeSinceStartup - _sessionPlaySegmentStart);
        _sessionPlaySegmentStart = -1f;
    }

    private float GetTotalSessionPlaySeconds()
    {
        float total = _sessionPlaySecondsAccumulated;
        if (_playSessionStarted && _sessionPlaySegmentStart >= 0f)
            total += Mathf.Max(0f, Time.realtimeSinceStartup - _sessionPlaySegmentStart);
        return total;
    }

    private void AccumulateOpenHelpReadTimeIfNeeded()
    {
        if (_roundHelpOpenUnscaledTime < 0f)
            return;
        float elapsed = Mathf.Max(0f, Time.unscaledTime - _roundHelpOpenUnscaledTime);
        _roundHelpReadSecondsThisRound += elapsed;
        _roundHelpReadSecondsSession += elapsed;
        _roundHelpOpenUnscaledTime = -1f;
    }

    private void FinalizeSessionAnalytics(bool flushToFirebase)
    {
        AccumulateOpenHelpReadTimeIfNeeded();
        FlushSessionPlayTimeSegment();
        if (!flushToFirebase)
            return;
        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsLoggedIn)
            return;

        var session = new GameSessionStats
        {
            totalSessionPlaySeconds = GetTotalSessionPlaySeconds(),
            playerDeckClickCount = _playerDeckClickCountSession,
            enemyDeckClickCount = _enemyDeckClickCountSession,
            roundHelpReadSeconds = _roundHelpReadSecondsSession,
            sessionEndedAt = DateTime.UtcNow.ToString("o")
        };
        string json = JsonUtility.ToJson(session);
        FirebaseManager.Instance.SaveLastSessionStats(json, (success, error) =>
        {
            if (!success && !string.IsNullOrEmpty(error))
                Debug.LogWarning("[GameManager] SaveLastSessionStats failed: " + error);
        });
        SaveGameStateToFirebase();
    }

    public void EndPlaySessionAndQuit()
    {
        FinalizeSessionAnalytics(flushToFirebase: true);
        QuitApplicationAfterOutroComic();
    }

    /// <summary>
    /// After a loss: RTDB round node is replaced with a clean in_progress snapshot (no stale match-order/word stats) while keeping loss/retry counts.
    /// </summary>
    private RoundSaveData BuildRoundRecordClearedAfterLoss(int chapterRoundIndex0Based)
    {
        int slot = Mathf.Clamp(chapterRoundIndex0Based, 0, RoundsPerChapterSession - 1);
        int globalRoundNumber = GameChapterConfig.ToGlobalRoundNumber(selectedChapterIndex, chapterRoundIndex0Based);
        int lr = _roundLossCountByRound[slot];
        return new RoundSaveData
        {
            roundNumber = globalRoundNumber,
            chapterNumber = GameChapterConfig.ToChapterNumber1Based(selectedChapterIndex),
            chapterRoundNumber = GameChapterConfig.ToChapterRoundNumber1Based(chapterRoundIndex0Based),
            legendType = selectedPlayerClass.ToString(),
            status = "in_progress",
            maxPairsPerRound = MaxPairsPerRound,
            lastSavedAt = DateTime.UtcNow.ToString("o"),
            totalRoundLosses = lr,
            roundRetryCount = lr,
            totalSurplusDamageAllRounds = totalSurplusDamage,
            totalScoreAllRounds = totalFinalScore,
            correctMatchPairOrder = Array.Empty<int>(),
            secondsBetweenCorrectMatches = Array.Empty<float>(),
            playerSideTotalWordsByMatchPair = Array.Empty<MatchPairTotalWordsEntry>(),
            enemySideTotalWordsByMatchPair = Array.Empty<MatchPairTotalWordsEntry>(),
            playerSideStopWordsByMatchPair = Array.Empty<MatchPairStopWordsEntry>(),
            enemySideStopWordsByMatchPair = Array.Empty<MatchPairStopWordsEntry>(),
            damageToEnemyByMatchSequence = Array.Empty<MatchSequenceDamageEntry>()
        };
    }

    private void RecordRoundLossAndOverwriteRealtimeRound()
    {
        if (currentRoundIndex < 0 || currentRoundIndex >= RoundsPerChapterSession)
            return;

        _roundLossCountByRound[currentRoundIndex]++;

#if FIREBASE_ENABLED && FIREBASE_REALTIME_DATABASE
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.IsLoggedIn)
        {
            SaveGameStateToFirebase();
            string json = JsonUtility.ToJson(BuildRoundRecordClearedAfterLoss(currentRoundIndex));
            int rn = GetGlobalRoundNumber();
            FirebaseManager.Instance.SaveRoundRecord(rn, json, (success, err) =>
            {
                if (!success && !string.IsNullOrEmpty(err))
                    Debug.LogWarning("[GameManager] SaveRoundRecord after round loss: " + err);
            });
        }
#endif
    }

    private static MatchPairTotalWordsEntry[] SortedCopyTotalWords(List<MatchPairTotalWordsEntry> source)
    {
        if (source == null || source.Count == 0)
            return Array.Empty<MatchPairTotalWordsEntry>();
        var copy = new List<MatchPairTotalWordsEntry>(source);
        copy.Sort((a, b) => a.matchPairNumber.CompareTo(b.matchPairNumber));
        return copy.ToArray();
    }

    private static MatchPairStopWordsEntry[] SortedCopyStopWords(List<MatchPairStopWordsEntry> source)
    {
        if (source == null || source.Count == 0)
            return Array.Empty<MatchPairStopWordsEntry>();
        var copy = new List<MatchPairStopWordsEntry>(source);
        copy.Sort((a, b) => a.matchPairNumber.CompareTo(b.matchPairNumber));
        return copy.ToArray();
    }

    private void InitializeRoundRecordsInFirebase()
    {
        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsLoggedIn)
            return;

        try
        {
            string r1 = JsonUtility.ToJson(BuildRoundSaveData(0, "pending"));
            string r2 = JsonUtility.ToJson(BuildRoundSaveData(1, "pending"));
            string r3 = JsonUtility.ToJson(BuildRoundSaveData(2, "pending"));

            FirebaseManager.Instance.InitializeChapterRoundRecords(selectedChapterIndex, r1, r2, r3, (success, error) =>
            {
                if (!success && !string.IsNullOrEmpty(error))
                    Debug.LogWarning("[GameManager] InitializeChapterRoundRecords failed: " + error);
                else if (success)
                {
                    int start = GameChapterConfig.ToGlobalRoundNumber(selectedChapterIndex, 0);
                    int end = GameChapterConfig.ToGlobalRoundNumber(selectedChapterIndex, RoundsPerChapterSession - 1);
                    Debug.Log($"[GameManager] Realtime DB: rounds/{start}..{end} placeholders written.");
                }
            });
        }
        catch (Exception ex)
        {
            Debug.LogError("[GameManager] InitializeRoundRecordsInFirebase failed: " + ex);
        }
    }

#if FIREBASE_ENABLED && FIREBASE_REALTIME_DATABASE
    /// <summary>
    /// Writes initial RTDB round placeholders after gameplay is up (avoids racing comic teardown / Firebase init).
    /// </summary>
    private IEnumerator DeferredInitialFirebaseSyncAfterGameplayStart()
    {
        yield return null;
        yield return null;

        const float step = 0.25f;
        for (float waited = 0f; waited < 15f; waited += step)
        {
            try
            {
                var f = FirebaseManager.Instance;
                if (f != null && f.IsRealtimeDatabaseReadyForUser)
                {
                    InitializeRoundRecordsInFirebase();
                    SaveCurrentRoundRecordToFirebase("in_progress");
                    Debug.Log("[GameManager] Deferred initial Firebase round sync complete.");
                    yield break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("[GameManager] Deferred initial Firebase sync failed: " + ex);
                yield break;
            }

            yield return new WaitForSecondsRealtime(step);
        }

        Debug.LogWarning("[GameManager] Realtime Database not ready within 15s; initial round records were not written.");
    }
#endif

    private void SaveCurrentRoundRecordToFirebase(string status)
    {
        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsLoggedIn)
            return;

        try
        {
            int globalRoundNumber = GetGlobalRoundNumber();
            string json = JsonUtility.ToJson(BuildRoundSaveData(currentRoundIndex, status));
            FirebaseManager.Instance.SaveRoundRecord(globalRoundNumber, json, (success, error) =>
            {
                if (!success && !string.IsNullOrEmpty(error))
                    Debug.LogWarning("[GameManager] SaveRoundRecord failed: " + error);
                else if (success)
                    Debug.Log($"[GameManager] Realtime DB: round {globalRoundNumber} (Ch {selectedChapterIndex + 1} R {currentRoundIndex + 1}) saved.");
            });
        }
        catch (Exception ex)
        {
            Debug.LogError("[GameManager] SaveCurrentRoundRecordToFirebase failed: " + ex);
        }
    }

    private void OnApplicationQuit()
    {
        if (_awaitingCodexRewrite)
            return;

        // If the player quits mid-round, persist in_progress. If they already won this round (results / outro / editor stop),
        // do not overwrite a completed RTDB write with in_progress — async ordering would leave round 3 stuck in_progress.
        bool roundWonSnapshot = enemyHealth <= 0 && matchedPairsCount >= MaxPairsPerRound;
        SaveCurrentRoundRecordToFirebase(roundWonSnapshot ? "completed" : "in_progress");
    }
    
    /// <summary>
    /// Hide all game UI elements (called when showing menu).
    /// </summary>
    private void HideGameUI()
    {
        // Hide background
        if (gameBackgroundImage != null)
            gameBackgroundImage.SetActive(false);
        
        // Hide card containers
        if (setAContainer != null)
            setAContainer.gameObject.SetActive(false);
        if (setBContainer != null)
            setBContainer.gameObject.SetActive(false);
        
        // Hide info panel (this hides all text and bars inside it)
        if (infoPanel != null)
            infoPanel.SetActive(false);
        
        // Hide card info boxes and profile images/borders (round-only UI)
        HideRoundOnlyUI();
        
        // Hide individual text elements (backup, in case InfoPanel is not assigned)
        if (roundNumberText != null)
            roundNumberText.gameObject.SetActive(false);
        if (enemyHealthText != null)
            enemyHealthText.gameObject.SetActive(false);
        if (turnCountText != null)
            turnCountText.gameObject.SetActive(false);
        
        // Hide panels
        if (gameWinPanel != null)
            gameWinPanel.SetActive(false);
        if (gameLosePanel != null)
            gameLosePanel.SetActive(false);
        if (roundLostCodexPanel != null)
            roundLostCodexPanel.SetActive(false);
        if (roundResultsPanel != null)
            roundResultsPanel.SetActive(false);

        HideRoundHelp(playClickSound: false);
        if (roundHelpButton != null)
            roundHelpButton.gameObject.SetActive(false);
    }
    
    /// <summary>
    /// Show all game UI elements (called when starting game).
    /// </summary>
    private void ShowGameUI()
    {
        // Show background
        if (gameBackgroundImage != null)
            gameBackgroundImage.SetActive(true);
        
        // Show card containers
        if (setAContainer != null)
            setAContainer.gameObject.SetActive(true);
        if (setBContainer != null)
            setBContainer.gameObject.SetActive(true);
        
        // Show info panel (this shows all text and bars inside it)
        if (infoPanel != null)
            infoPanel.SetActive(true);
        
        // Card info boxes and profile images are shown only during active rounds (see StartRound / HideRoundOnlyUI)
        
        // Show individual text elements (backup, in case InfoPanel is not assigned)
        if (roundNumberText != null)
            roundNumberText.gameObject.SetActive(true);
        if (enemyHealthText != null)
            enemyHealthText.gameObject.SetActive(true);
        if (turnCountText != null)
            turnCountText.gameObject.SetActive(true);

        if (roundHelpButton != null)
            roundHelpButton.gameObject.SetActive(true);
        HideRoundHelp(playClickSound: false);
    }

    public void ShowRoundHelp(bool fromTutorialAutoOpen = false)
    {
        if (!fromTutorialAutoOpen)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayUIButtonClick();
            roundHelpButtonPressCount++;
        }
        roundHelpPageIndex = 0;
        if (roundHelpPanel != null)
            roundHelpPanel.SetActive(true);
        _roundHelpOpenUnscaledTime = Time.unscaledTime;
        ApplyRoundHelpPage();
    }

    public void HideRoundHelp(bool playClickSound = true)
    {
        if (playClickSound && AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        AccumulateOpenHelpReadTimeIfNeeded();
        roundHelpPageIndex = 0;
        if (roundHelpPanel != null)
            roundHelpPanel.SetActive(false);
    }

    private void OnRoundHelpPrevClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (!HasConfiguredRoundHelpPages())
            return;
        if (roundHelpPageIndex > 0)
        {
            roundHelpPageIndex--;
            ApplyRoundHelpPage();
        }
    }

    private void OnRoundHelpNextClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (!HasConfiguredRoundHelpPages())
            return;
        int lastPage = GetRoundHelpLastPageIndex();
        if (roundHelpPageIndex < lastPage)
        {
            roundHelpPageIndex++;
            ApplyRoundHelpPage();
        }
    }

    private int GetRoundHelpLastPageIndex()
    {
        if (roundHelpPages == null)
            return -1;
        int last = -1;
        for (int i = 0; i < roundHelpPages.Length; i++)
        {
            if (roundHelpPages[i] != null)
                last = i;
        }
        return last;
    }

    private bool HasConfiguredRoundHelpPages()
    {
        return GetRoundHelpLastPageIndex() >= 0;
    }

    /// <summary>
    /// Uses only assigned help pages. Next is hidden on the last page (e.g. page 3 of 3).
    /// </summary>
    private void ApplyRoundHelpPage()
    {
        if (!HasConfiguredRoundHelpPages())
        {
            if (roundHelpPrevButton != null)
                roundHelpPrevButton.gameObject.SetActive(false);
            if (roundHelpNextButton != null)
                roundHelpNextButton.gameObject.SetActive(false);
            return;
        }

        int lastPage = GetRoundHelpLastPageIndex();
        roundHelpPageIndex = Mathf.Clamp(roundHelpPageIndex, 0, lastPage);

        for (int i = 0; i < roundHelpPages.Length; i++)
        {
            var page = roundHelpPages[i];
            if (page != null)
                page.SetActive(i == roundHelpPageIndex);
        }

        if (roundHelpPrevButton != null)
            roundHelpPrevButton.gameObject.SetActive(roundHelpPageIndex > 0);
        if (roundHelpNextButton != null)
            roundHelpNextButton.gameObject.SetActive(roundHelpPageIndex < lastPage);
    }
    
    /// <summary>
    /// Hide card info boxes and profile images/borders. Call when leaving a round (results, comic, menus).
    /// </summary>
    public void HideRoundOnlyUI()
    {
        if (playerSideCardInfoBox != null)
            playerSideCardInfoBox.SetActive(false);
        if (enemySideCardInfoBox != null)
            enemySideCardInfoBox.SetActive(false);
        if (userProfileBorder != null)
            userProfileBorder.SetActive(false);
        if (enemyProfileBorder != null)
            enemyProfileBorder.SetActive(false);
        if (userProfileImage != null)
        {
            userProfileImage.gameObject.SetActive(false);
            if (userProfileImage.transform.parent != null && userProfileImage.transform.parent.name.Contains("Profile"))
                userProfileImage.transform.parent.gameObject.SetActive(false);
        }
        if (enemyProfileImage != null)
        {
            enemyProfileImage.gameObject.SetActive(false);
            if (enemyProfileImage.transform.parent != null && enemyProfileImage.transform.parent.name.Contains("Profile"))
                enemyProfileImage.transform.parent.gameObject.SetActive(false);
        }
        if (confirmPairButton != null)
            confirmPairButton.gameObject.SetActive(false);
    }
    
    /// <summary>
    /// Show card info boxes and profile images/borders. Call only when a round is active.
    /// </summary>
    private void ShowRoundOnlyUI()
    {
        if (playerSideCardInfoBox != null)
            playerSideCardInfoBox.SetActive(true);
        if (enemySideCardInfoBox != null)
            enemySideCardInfoBox.SetActive(true);
        if (userProfileBorder != null)
            userProfileBorder.SetActive(true);
        if (enemyProfileBorder != null)
            enemyProfileBorder.SetActive(true);
        if (userProfileImage != null)
        {
            userProfileImage.gameObject.SetActive(true);
            if (userProfileImage.transform.parent != null)
                userProfileImage.transform.parent.gameObject.SetActive(true);
        }
        if (enemyProfileImage != null)
        {
            enemyProfileImage.gameObject.SetActive(true);
            if (enemyProfileImage.transform.parent != null)
                enemyProfileImage.transform.parent.gameObject.SetActive(true);
        }
        if (confirmPairButton != null)
            confirmPairButton.gameObject.SetActive(true);
    }
    
    /// <summary>
    /// Get the selected player class.
    /// </summary>
    public PlayerClass GetSelectedPlayerClass()
    {
        return selectedPlayerClass;
    }

    public int GetSelectedChapterIndex()
    {
        return selectedChapterIndex;
    }
    
    /// <summary>
    /// Load a specific round without class selection (for Load Game feature).
    /// </summary>
    public void LoadGame(int chapterRoundIndex, int chapterIndex0Based = 0)
    {
        if (!GameChapterConfig.IsValidChapterIndex(chapterIndex0Based))
        {
            Debug.LogError($"GameManager: Invalid chapter index {chapterIndex0Based}.");
            return;
        }
        if (chapterRoundIndex < 0 || chapterRoundIndex >= RoundsPerChapterSession)
        {
            Debug.LogError($"GameManager: Invalid round index {chapterRoundIndex}. Must be between 0 and {RoundsPerChapterSession - 1}.");
            return;
        }

        selectedChapterIndex = chapterIndex0Based;
        
        // Use a default class if none selected (for load game)
        if (selectedPlayerClass == 0 && System.Enum.IsDefined(typeof(PlayerClass), 0))
        {
            selectedPlayerClass = PlayerClass.Humans; // Default to Humans if no class selected
        }
        
        Debug.Log($"Loading Chapter {selectedChapterIndex + 1} Round {chapterRoundIndex + 1} (global {GetGlobalRoundNumber(chapterRoundIndex)}) with class: {selectedPlayerClass}");
        _awaitingCodexRewrite = false;
        for (int i = 0; i < _roundLossCountByRound.Length; i++)
            _roundLossCountByRound[i] = 0;

        ApplyChapterPresentation();
        
        // Show game UI elements
        ShowGameUI();
        
        // Update user profile image based on selected class
        UpdateUserProfileImage();
        
        // Start the specified round
        StartRound(chapterRoundIndex);
#if FIREBASE_ENABLED && FIREBASE_REALTIME_DATABASE
        StartCoroutine(DeferredInitialFirebaseSyncAfterGameplayStart());
#endif
    }
    
    /// <summary>
    /// Start a new round with the given index.
    /// </summary>
    private bool HasAnyChapterOrLegacyRoundData()
    {
        if (chapterDataList != null && chapterDataList.Count > 0)
        {
            foreach (var ch in chapterDataList)
            {
                if (ch != null && ch.HasAllRoundsAssigned)
                    return true;
            }
        }
        return roundDataList != null && roundDataList.Count >= RoundsPerChapterSession;
    }

    private RoundData ResolveRoundData(int chapterRoundIndex0Based)
    {
        if (chapterRoundIndex0Based < 0 || chapterRoundIndex0Based >= RoundsPerChapterSession)
            return null;

        if (chapterDataList != null
            && selectedChapterIndex >= 0
            && selectedChapterIndex < chapterDataList.Count)
        {
            var chapter = chapterDataList[selectedChapterIndex];
            if (chapter != null)
            {
                var round = chapter.GetRound(chapterRoundIndex0Based);
                if (round != null)
                    return round;
                Debug.LogWarning(
                    $"GameManager: Chapter '{chapter.chapterTitle}' round {chapterRoundIndex0Based + 1} is not assigned. Falling back to legacy Round Data List.");
            }
        }

        if (roundDataList != null && chapterRoundIndex0Based < roundDataList.Count)
            return roundDataList[chapterRoundIndex0Based];

        return null;
    }

    private void StartRound(int roundIndex)
    {
        if (roundIndex < 0 || roundIndex >= RoundsPerChapterSession)
        {
            Debug.LogError($"GameManager: Invalid round index {roundIndex}");
            return;
        }

        currentRoundIndex = roundIndex;
        _isCompletingRound = false;
        ResetWaveVitalsForNewRound();
        Debug.Log($"[GameManager] StartRound({roundIndex}) → wave {currentRoundIndex + 1}/{RoundsPerChapterSession} (chapter {selectedChapterIndex + 1}) enemyHealthPerRound={enemyHealthPerRound} maxTurnsPerRound={maxTurnsPerRound}");

        RoundData roundData = ResolveRoundData(roundIndex);
        if (roundData == null)
        {
            Debug.LogError($"GameManager: No Round Data for chapter {selectedChapterIndex + 1}, round {roundIndex + 1}.");
            UpdateInfoDisplay();
            return;
        }
        
        currentRoundSurplusDamage = 0; // Reset surplus damage for new round
        currentRoundTotalDamage = 0; // Reset total damage dealt this round
        incorrectMatchesThisRound = 0; // Reset incorrect match counter
        roundHelpButtonPressCount = 0;
        turnCountAtBossDefeat = 0;
        roundStartTime = Time.time; // Mark round start time for duration tracking
        matchedPairsCount = 0;
        currentRoundMatchedContextWordTotal = 0;
        currentRoundMatchedNonStopWordTotal = 0;
        _correctMatchPairOrderChrono.Clear();
        _secondsBetweenCorrectMatchesChrono.Clear();
        _playerSideTotalWordsByMatchPair.Clear();
        _enemySideTotalWordsByMatchPair.Clear();
        _playerSideStopWordsByMatchPair.Clear();
        _enemySideStopWordsByMatchPair.Clear();
        _damageToEnemyByMatchSequence.Clear();
        _timeAtLastCorrectMatch = -1f;
        selectedSetBCard = null;
        selectedSetACard = null;
        matchedSetBCards.Clear();
        
        // Clear card info display boxes and show round-only UI (card info boxes + profiles)
        UpdatePlayerSideCardInfo(null);
        UpdateEnemySideCardInfo(null);
        ShowRoundOnlyUI();
        
        // Enemy portrait: chapter override, then GameManager default
        Sprite chapterEnemy = null;
        if (chapterDataList != null
            && selectedChapterIndex >= 0
            && selectedChapterIndex < chapterDataList.Count
            && chapterDataList[selectedChapterIndex] != null)
        {
            chapterEnemy = chapterDataList[selectedChapterIndex].enemyProfileSprite;
        }
        if (chapterEnemy != null)
            SetEnemyProfileSprite(chapterEnemy);
        else if (enemyProfileSprite != null)
            SetEnemyProfileSprite(enemyProfileSprite);
        
        // Reset class damage baseline (per-legend multiplier only; no combo/turn tricks)
        currentRoundFinalScore = 0;
        
        // Note: totalFinalScore is NOT reset - it accumulates across rounds
        
        // Clear existing cards
        ClearCards();
        
        // Create SET A cards (always visible)
        CreateSetACards(roundData.setACards);
        
        // Create SET B cards (start face down)
        CreateSetBCards(roundData.setBCards);
        
        // Update UI
        UpdateInfoDisplay();
        
        if (gameWinPanel != null)
            gameWinPanel.SetActive(false);
        if (gameLosePanel != null)
            gameLosePanel.SetActive(false);
        if (roundLostCodexPanel != null)
            roundLostCodexPanel.SetActive(false);
        if (roundResultsPanel != null)
            roundResultsPanel.SetActive(false);

        if (selectedChapterIndex == 0 && roundIndex == 0)
            ShowRoundHelp(fromTutorialAutoOpen: true);
    }
    
    /// <summary>
    /// Create and display SET A cards (left side, always visible).
    /// </summary>
    private void CreateSetACards(List<CardData> cards)
    {
        if (setAContainer == null || cardPrefab == null)
        {
            Debug.LogError("GameManager: SET A container or card prefab not assigned!");
            return;
        }
        
        setACards.Clear();
        
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null)
                continue;
                
            GameObject cardObj = Instantiate(cardPrefab, setAContainer);
            CardUI cardUI = cardObj.GetComponent<CardUI>();
            
            if (cardUI == null)
            {
                Debug.LogError("GameManager: Card prefab does not have CardUI component!");
                Destroy(cardObj);
                continue;
            }
            
            cardUI.Initialize(cards[i], isSetA: true);
            cardUI.OnCardClicked += HandleSetACardClicked;
            cardUI.SetInteractable(true);
            
            setACards.Add(cardUI);
        }
    }
    
    /// <summary>
    /// Create and display SET B cards (right side, start face down).
    /// </summary>
    private void CreateSetBCards(List<CardData> cards)
    {
        if (setBContainer == null || cardPrefab == null)
        {
            Debug.LogError("GameManager: SET B container or card prefab not assigned!");
            return;
        }
        
        setBCards.Clear();
        
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null)
                continue;
                
            GameObject cardObj = Instantiate(cardPrefab, setBContainer);
            CardUI cardUI = cardObj.GetComponent<CardUI>();
            
            if (cardUI == null)
            {
                Debug.LogError("GameManager: Card prefab does not have CardUI component!");
                Destroy(cardObj);
                continue;
            }
            
            cardUI.Initialize(cards[i], isSetA: false);
            cardUI.OnCardClicked += HandleSetBCardClicked;
            cardUI.SetInteractable(true);
            
            setBCards.Add(cardUI);
        }
    }
    
    /// <summary>
    /// Handle click on a SET A card (selection only; no turn consumed). Player confirms with Confirm Pair button.
    /// </summary>
    private void HandleSetACardClicked(CardUI cardUI)
    {
        RegisterPlayerDeckClick();

        // Cannot select already matched SET A card
        int cardAIndex = setACards.IndexOf(cardUI);
        if (IsSetACardMatched(cardAIndex))
        {
            Debug.Log("This SET A card is already matched.");
            return;
        }
        
        // Update selection only — does not consume a turn or attempt match
        if (selectedSetACard != null)
            selectedSetACard.SetSelected(false);
        selectedSetACard = cardUI;
        cardUI.SetSelected(true);
        UpdatePlayerSideCardInfo(cardUI.GetCardData());
    }
    
    /// <summary>
    /// Called when the player clicks Confirm Pair. Attempts to match the selected SET A and SET B cards (consumes a turn).
    /// </summary>
    public void OnConfirmPairClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (selectedSetACard == null)
        {
            Debug.Log("Select a card from your side (SET A) first.");
            return;
        }
        if (selectedSetBCard == null)
        {
            Debug.Log("Select a card from the enemy side (SET B) first.");
            return;
        }
        
        int cardAIndex = setACards.IndexOf(selectedSetACard);
        if (IsSetACardMatched(cardAIndex))
        {
            Debug.Log("This SET A card is already matched.");
            return;
        }
        int cardBIndex = setBCards.IndexOf(selectedSetBCard);
        if (cardBIndex < 0 || matchedSetBCards.Contains(cardBIndex))
        {
            Debug.Log("This SET B card is already matched.");
            return;
        }
        
        turnCount++;
        UpdateInfoDisplay();
        CheckMatch(selectedSetACard, selectedSetBCard);
    }
    
    /// <summary>
    /// Handle click on a SET B card (reveal/selection).
    /// </summary>
    private void HandleSetBCardClicked(CardUI cardUI)
    {
        RegisterEnemyDeckClick();

        // Cannot select if already matched
        int cardIndex = setBCards.IndexOf(cardUI);
        if (matchedSetBCards.Contains(cardIndex))
        {
            Debug.Log("This SET B card is already matched.");
            return;
        }
        
        // If another SET B card is currently selected, flip it back down and clear selection
        if (selectedSetBCard != null && selectedSetBCard != cardUI)
        {
            selectedSetBCard.SetSelected(false);
            int prevIndex = setBCards.IndexOf(selectedSetBCard);
            if (!matchedSetBCards.Contains(prevIndex))
                selectedSetBCard.Hide();
        }
        
        // Reveal and select the clicked SET B card (show front)
        cardUI.Reveal();
        selectedSetBCard = cardUI;
        cardUI.SetSelected(true);
        UpdateEnemySideCardInfo(cardUI.GetCardData());
        
        Debug.Log($"Selected SET B card with MatchID: {cardUI.GetCardData().matchID}");
    }
    
    /// <summary>
    /// Check if a SET A card is already matched.
    /// </summary>
    private bool IsSetACardMatched(int cardAIndex)
    {
        // Check if this SET A card's MatchID has been matched with any SET B card
        if (cardAIndex < 0 || cardAIndex >= setACards.Count)
            return false;
            
        CardData cardAData = setACards[cardAIndex].GetCardData();
        if (cardAData == null)
            return false;
            
        // Check if any matched SET B card has the same MatchID
        foreach (int matchedBIndex in matchedSetBCards)
        {
            if (matchedBIndex >= 0 && matchedBIndex < setBCards.Count)
            {
                CardData cardBData = setBCards[matchedBIndex].GetCardData();
                if (cardBData != null && cardAData.matchID == cardBData.matchID)
                {
                    return true;
                }
            }
        }
        
        return false;
    }
    
    /// <summary>
    /// Check if two cards match and handle the result.
    /// Parameters: setACard = SET A card clicked, setBCard = selected SET B card
    /// </summary>
    private void CheckMatch(CardUI setACard, CardUI setBCard)
    {
        CardData cardA = setACard.GetCardData();
        CardData cardB = setBCard.GetCardData();
        
        if (cardA.matchID == cardB.matchID)
        {
            // Match found! (Correct match)
            // Note: Turn was already consumed in HandleSetACardClicked for all classes
            int cardBIndex = setBCards.IndexOf(setBCard);
            matchedSetBCards.Add(cardBIndex);
            matchedPairsCount++;

            int pairNum = cardA.matchID;
            _correctMatchPairOrderChrono.Add(pairNum);
            float nowCorrect = Time.time;
            if (_timeAtLastCorrectMatch >= 0f)
                _secondsBetweenCorrectMatchesChrono.Add(nowCorrect - _timeAtLastCorrectMatch);
            _timeAtLastCorrectMatch = nowCorrect;

            _playerSideTotalWordsByMatchPair.Add(new MatchPairTotalWordsEntry
            {
                matchPairNumber = pairNum,
                totalWords = CardDescriptionWordStats.CountContextWords(cardA != null ? cardA.description : null)
            });
            _enemySideTotalWordsByMatchPair.Add(new MatchPairTotalWordsEntry
            {
                matchPairNumber = pairNum,
                totalWords = CardDescriptionWordStats.CountContextWords(cardB != null ? cardB.description : null)
            });
            _playerSideStopWordsByMatchPair.Add(new MatchPairStopWordsEntry
            {
                matchPairNumber = pairNum,
                stopWords = CardDescriptionWordStats.CountStopWords(cardA != null ? cardA.description : null)
            });
            _enemySideStopWordsByMatchPair.Add(new MatchPairStopWordsEntry
            {
                matchPairNumber = pairNum,
                stopWords = CardDescriptionWordStats.CountStopWords(cardB != null ? cardB.description : null)
            });
            
            currentRoundMatchedContextWordTotal +=
                CardDescriptionWordStats.CountContextWords(cardA != null ? cardA.description : null)
                + CardDescriptionWordStats.CountContextWords(cardB != null ? cardB.description : null);
            currentRoundMatchedNonStopWordTotal +=
                CardDescriptionWordStats.CountNonStopWords(cardA != null ? cardA.description : null)
                + CardDescriptionWordStats.CountNonStopWords(cardB != null ? cardB.description : null);
            
            // Calculate base damage
            int baseDamage = cardA.atk + cardB.atk;
            float multiplier = cardA.GetElementalMultiplierAgainst(cardB.element);
            
            // Per-legend damage on match: Humans 1×, Elves 1.5×, Orcs 2×, Dwarfs 2.5× (element multipliers still apply).
            multiplier *= GetLegendDamageMultiplier(selectedPlayerClass);
            
            int finalDamage = Mathf.RoundToInt(baseDamage * multiplier);
            currentRoundTotalDamage += finalDamage; // Round damage = total damage done by the player
            _damageToEnemyByMatchSequence.Add(new MatchSequenceDamageEntry
            {
                matchSequence = matchedPairsCount,
                damageToEnemy = finalDamage
            });

            // Apply damage to enemy health; surplus = total damage - enemy health (overkill)
            if (enemyHealth > 0)
            {
                if (finalDamage >= enemyHealth)
                {
                    // Enemy dies, surplus = this hit's overkill
                    if (turnCountAtBossDefeat == 0)
                        turnCountAtBossDefeat = turnCount;
                    int surplus = finalDamage - enemyHealth;
                    currentRoundSurplusDamage += surplus;
                    totalSurplusDamage += surplus;
                    enemyHealth = 0;
                }
                else
                {
                    enemyHealth -= finalDamage;
                }
            }
            else
            {
                // Enemy already dead, all damage is surplus
                currentRoundSurplusDamage += finalDamage;
                totalSurplusDamage += finalDamage;
            }
            
            UpdateInfoDisplay();
            
            Debug.Log($"Match found! Damage: {finalDamage}, Enemy Health: {enemyHealth}, Surplus: {currentRoundSurplusDamage}");
            
            // Spawn match effect over both cards
            SpawnMatchEffect(setACard, setBCard);
            
            // Disable interaction for matched cards
            setACard.SetInteractable(false);
            setBCard.SetInteractable(false);
            
            // Clear selection and display boxes
            setACard.SetSelected(false);
            setBCard.SetSelected(false);
            selectedSetBCard = null;
            selectedSetACard = null;
            UpdatePlayerSideCardInfo(null);
            UpdateEnemySideCardInfo(null);
            
            // Check if round is complete (all matches done) - only trigger once per round
            if (matchedPairsCount >= MaxPairsPerRound && !_isCompletingRound)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayLegendMatchCorrect(selectedPlayerClass);
                _isCompletingRound = true;
                StartCoroutine(CompleteRound());
            }
            else
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayMatchCorrect();
                    AudioManager.Instance.PlayLegendMatchCorrect(selectedPlayerClass);
                }

                // Check if turn limit exceeded after processing this match
                if (turnCount > maxTurnsPerRound && matchedPairsCount < MaxPairsPerRound)
                {
                    GameOver(false);
                    return;
                }
            }
        }
        else
        {
            // No match
            incorrectMatchesThisRound++;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMatchIncorrect();
                AudioManager.Instance.PlayLegendMatchIncorrect(selectedPlayerClass);
            }

            // Flip SET B card back down
            int turnsRemaining = maxTurnsPerRound - turnCount;
            Debug.Log($"No match. Turns remaining: {turnsRemaining}");
            
            // Flip back down after a short delay
            StartCoroutine(FlipCardBackDown(setBCard));
            
            // Check for failure (turn limit exceeded and not all matches complete)
            if (turnCount > maxTurnsPerRound && matchedPairsCount < MaxPairsPerRound)
            {
                GameOver(false);
                return;
            }
        }
    }
    
    /// <summary>
    /// Flip a SET B card back down after incorrect match.
    /// </summary>
    private IEnumerator FlipCardBackDown(CardUI card)
    {
        yield return new WaitForSeconds(1.0f); // Wait 1 second before flipping
        
        if (card != null && !matchedSetBCards.Contains(setBCards.IndexOf(card)))
        {
            card.Hide();
            card.SetSelected(false);
            // Clear selection if this was the selected card
            if (selectedSetBCard == card)
            {
                selectedSetBCard = null;
                UpdateEnemySideCardInfo(null);
            }
        }
    }
    
    /// <summary>
    /// Complete the current round and show results panel.
    /// </summary>
    private IEnumerator CompleteRound()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayRoundWon();

        yield return new WaitForSeconds(1.0f);
        
        Debug.Log($"Chapter {selectedChapterIndex + 1} Round {currentRoundIndex + 1} (global {GetGlobalRoundNumber()}) complete! Enemy Health: {enemyHealth}, Surplus: {currentRoundSurplusDamage}, Turns: {turnCount}");

        AccumulateOpenHelpReadTimeIfNeeded();

        foreach (var card in setACards)
        {
            if (card != null)
                card.SetInteractable(false);
        }
        foreach (var card in setBCards)
        {
            if (card != null)
                card.SetInteractable(false);
        }

        // Show results before Firebase so a build-time Firestore/RTDB fault cannot block wave progression UI.
        ShowRoundResults();
        Debug.Log($"[GameManager] Round results shown for wave {currentRoundIndex + 1}/{RoundsPerChapterSession}. Tap Next to continue.");

        PersistRoundCompletionToFirebase();
    }

    /// <summary>Firestore + RTDB writes after a won round. Runs after results UI is visible.</summary>
    private void PersistRoundCompletionToFirebase()
    {
        if (FirebaseManager.Instance == null)
            return;

        try
        {
            float roundTimeSeconds = Mathf.Max(0f, Time.time - roundStartTime);
            int enemyHealthEnd = enemyHealth;
            int matchedPairs = matchedPairsCount;
            bool roundWon = matchedPairsCount >= MaxPairsPerRound && enemyHealthEnd <= 0;
            int turnsRemaining = Mathf.Max(0, maxTurnsPerRound - turnCount);

            FirebaseManager.Instance.LogRoundStats(
                selectedPlayerClass.ToString(),
                GetGlobalRoundNumber(),
                GameChapterConfig.ToChapterNumber1Based(selectedChapterIndex),
                GameChapterConfig.ToChapterRoundNumber1Based(currentRoundIndex),
                roundTimeSeconds,
                incorrectMatchesThisRound,
                currentRoundSurplusDamage,
                currentRoundTotalDamage,
                turnCount,
                enemyHealthEnd,
                matchedPairs,
                MaxPairsPerRound,
                roundWon,
                turnsRemaining,
                totalSurplusDamage,
                totalFinalScore,
                currentRoundMatchedContextWordTotal,
                currentRoundMatchedNonStopWordTotal,
                roundHelpButtonPressCount,
                turnCountAtBossDefeat,
                _playerDeckClickCountThisRound,
                _enemyDeckClickCountThisRound,
                _roundHelpReadSecondsThisRound,
                GetTotalSessionPlaySeconds(),
                _playerDeckClickCountSession,
                _enemyDeckClickCountSession,
                _roundHelpReadSecondsSession,
                SortedCopyDamageToEnemy(_damageToEnemyByMatchSequence)
            );
            SaveGameStateToFirebase();
            SaveCurrentRoundRecordToFirebase("completed");
            Debug.Log("[GameManager] PersistRoundCompletionToFirebase: save requests queued.");
        }
        catch (Exception ex)
        {
            Debug.LogError("[GameManager] PersistRoundCompletionToFirebase failed: " + ex);
        }
    }
    
    /// <summary>
    /// Sets label on the round results action button (TMP child, or legacy UI Text).
    /// </summary>
    private void SetNextRoundButtonCaption(string caption)
    {
        if (nextRoundButton == null || caption == null) return;
        var tmp = nextRoundButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.text = caption;
            return;
        }
        var legacy = nextRoundButton.GetComponentInChildren<Text>(true);
        if (legacy != null)
            legacy.text = caption;
    }
    
    /// <summary>
    /// Display the round results panel with round statistics.
    /// </summary>
    private void ShowRoundResults()
    {
        HideRoundHelp(playClickSound: false);

        // Hide panel first so we only show it once with the correct values (no duplicate/stale content)
        if (roundResultsPanel != null)
            roundResultsPanel.SetActive(false);
        
        // Hide round-only UI (card info boxes and profiles) when showing results
        HideRoundOnlyUI();
        
        // Round damage = total damage done by the player this round (already tracked).
        // Surplus damage = total damage - enemy health (already tracked in currentRoundSurplusDamage).
        // Damage uses per-legend multiplier only (see GetLegendDamageMultiplier).
        
        // Update all results text while panel is hidden, then show once with correct values (avoids duplicate/stale display)
        if (roundResultsTitleText != null)
            roundResultsTitleText.text = $"Wave {currentRoundIndex + 1} is complete.";
        if (roundResultsTurnsText != null)
            roundResultsTurnsText.text = string.Empty;
        if (roundResultsSurplusDamageText != null)
            roundResultsSurplusDamageText.text = string.Empty;
        if (nextRoundButton != null)
        {
            nextRoundButton.gameObject.SetActive(true);
            bool isFinalRound = currentRoundIndex >= RoundsPerChapterSession - 1;
            SetNextRoundButtonCaption(isFinalRound ? "End Battle" : "Next Round");
        }
        
        // Show panel only after text is set so only one correct set of values is visible
        if (roundResultsPanel != null)
            roundResultsPanel.SetActive(true);
    }
    
    /// <summary>
    /// Proceed to the next round. Called by the Next button.
    /// </summary>
    public void ProceedToNextRound()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        Debug.Log($"[GameManager] ProceedToNextRound clicked. currentRoundIndex={currentRoundIndex} (1-based wave {currentRoundIndex + 1}/{RoundsPerChapterSession}), selectedChapterIndex={selectedChapterIndex}");
        // Hide round-only UI (card info boxes and profiles) before proceeding
        HideRoundOnlyUI();
        
        // Hide round results panel
        if (roundResultsPanel != null)
        {
            roundResultsPanel.SetActive(false);
        }
        
        if (currentRoundIndex < RoundsPerChapterSession - 1)
        {
            ShowGameUI();
            StartRound(currentRoundIndex + 1);
        }
        else
        {
            Debug.Log($"[GameManager] Final wave reached for this chapter (wave {currentRoundIndex + 1}/{RoundsPerChapterSession}). Showing chapter outro.");
            if (!TryShowChapterCompleteComic())
                ShowGenericChapterOutroComic();
        }
    }
    
    /// <summary>After wave 3: chapter outro comic when configured (Ch1 legacy fields or Ch2–4 before/after round data).</summary>
    private bool TryShowChapterCompleteComic()
    {
        if (comicPanelManager == null)
        {
            Debug.LogWarning("[GameManager] ComicPanelManager is not assigned — cannot show chapter end comic.");
            return false;
        }

        if (selectedChapterIndex == 0)
            return TryShowChapter1CompleteComic();

        if (selectedChapterIndex == 3)
            return TryShowChapter4CompleteComicChain();

        ChapterRoundComicData data = GetChapterRoundComicData(selectedChapterIndex);
        if (data == null || !data.HasAfterRoundContent())
        {
            Debug.LogWarning(
                $"[GameManager] Chapter {selectedChapterIndex + 1} after-round comic is not configured. " +
                $"On GameManager assign Chapter {selectedChapterIndex + 1} Comics → After round (background and/or any of the 6 panels). " +
                "If you expected this after wave 1, note: 'After round' plays only after wave 3 when you click End Battle.");
            return false;
        }

        HideGameUI();
        Debug.Log(
            $"Chapter {selectedChapterIndex + 1} complete (3/3 waves)! Total Surplus Damage: {totalSurplusDamage} — showing after-round comic.");
        comicPanelManager.ShowComic(
            EndPlaySessionAndQuit,
            data.backgroundAfterRound,
            data.GetPanelsAfterRoundOrNull(),
            data.GetPanelSizesAfterRoundOrNull(),
            (int)ComicChapterExtensions.GetAfterRoundForChapter(selectedChapterIndex),
            "To be continued");
        return true;
    }

    /// <summary>Chapter 4 wave 3: chapter outro (Next) then game-complete finale (End).</summary>
    private bool TryShowChapter4CompleteComicChain()
    {
        if (comicPanelManager == null)
        {
            Debug.LogWarning("[GameManager] ComicPanelManager is not assigned — cannot show Chapter 4 outro.");
            return false;
        }

        bool hasChapterOutro = comicChapter4 != null && comicChapter4.HasAfterRoundContent();
        bool hasGameFinale = HasGameCompleteContent();

        if (!hasChapterOutro && !hasGameFinale)
        {
            Debug.LogWarning(
                "[GameManager] Chapter 4 finale is not configured. Assign Chapter 4 Comics → After round " +
                "and/or Game Complete comic fields on GameManager.");
            return false;
        }

        HideGameUI();

        if (hasChapterOutro)
        {
            Debug.Log(
                $"Chapter 4 complete (3/3 waves)! Total Surplus Damage: {totalSurplusDamage} — showing chapter after-round comic (Next).");
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayComicChapter4AfterRoundMusic();
            comicPanelManager.ShowComic(
                hasGameFinale ? (System.Action)ShowGameCompleteComic : EndPlaySessionAndQuit,
                comicChapter4.backgroundAfterRound,
                comicChapter4.GetPanelsAfterRoundOrNull(),
                comicChapter4.GetPanelSizesAfterRoundOrNull(),
                (int)ComicChapter.Chapter4AfterRound,
                hasGameFinale ? "Next" : "End");
            return true;
        }

        ShowGameCompleteComic();
        return true;
    }

    private void ShowGameCompleteComic()
    {
        if (comicPanelManager == null || !HasGameCompleteContent())
        {
            EndPlaySessionAndQuit();
            return;
        }

        HideGameUI();
        Debug.Log("Final game-complete comic — End.");
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayComicGameCompleteMusic();
        comicPanelManager.ShowComic(
            EndPlaySessionAndQuit,
            ResolveGameCompleteBackground(),
            GetComicGameCompletePanels(),
            GetComicGameCompletePanelSizes(),
            (int)ComicChapter.AfterRound4,
            "End");
    }

    private bool HasGameCompleteContent()
    {
        if (comicBackgroundGameComplete != null || comicBackgroundAfterRound4 != null)
            return true;
        return GetComicGameCompletePanels() != null;
    }

    private Sprite ResolveGameCompleteBackground()
    {
        if (comicBackgroundGameComplete != null)
            return comicBackgroundGameComplete;
        return comicBackgroundAfterRound4;
    }

    private Sprite[] GetComicGameCompletePanels()
    {
        if (comicGameCompletePanels == null || comicGameCompletePanels.Length < 6)
            return null;
        for (int i = 0; i < comicGameCompletePanels.Length; i++)
        {
            if (comicGameCompletePanels[i] != null)
                return comicGameCompletePanels;
        }
        return null;
    }

    private Vector2[] GetComicGameCompletePanelSizes()
    {
        if (comicGameCompletePanelSizes == null || comicGameCompletePanelSizes.Length < 6)
            return null;
        return comicGameCompletePanelSizes;
    }

    private bool TryShowChapter1CompleteComic()
    {
        Sprite background = ResolveChapter1CompleteBackground();
        Sprite[] panels = GetComicChapter1CompletePanels();
        if (background == null && panels == null)
        {
            Debug.LogWarning(
                "[GameManager] Chapter 1 after-round comic is not set up. Assign Comic Background Chapter 1 Complete " +
                "and/or Comic Chapter 1 Complete Panels. On ComicPanelManager assign Chapter1_Complete at container index 7.");
            return false;
        }

        HideGameUI();
        Debug.Log($"Chapter 1 complete (3/3 waves)! Total Surplus Damage: {totalSurplusDamage} — showing Chapter 1 after-round comic.");
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayComicChapter1CompleteMusic();
        comicPanelManager.ShowComic(
            EndPlaySessionAndQuit,
            background,
            panels,
            GetComicChapter1CompletePanelSizes(),
            (int)ComicChapter.Chapter1Complete,
            "To be continued");
        return true;
    }

    /// <summary>
    /// Shows the before-round comic after legend select (Ch1 legacy fields or Ch2–4 ChapterRoundComicData).
    /// </summary>
    public bool TryShowBeforeRoundComic(int chapterIndex0Based, System.Action onComplete)
    {
        if (comicPanelManager == null || onComplete == null)
            return false;

        if (chapterIndex0Based == 0)
        {
            Sprite background = comicBackgroundChapter1RoundBefore;
            Sprite[] panels = GetComicChapter1RoundBeforePanels();
            if (background == null && panels == null)
                return false;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayComicChapter1RoundBeforeMusic();
            comicPanelManager.ShowComic(
                onComplete,
                background,
                panels,
                GetComicChapter1RoundBeforePanelSizes(),
                (int)ComicChapter.Chapter1RoundBefore);
            return true;
        }

        ChapterRoundComicData data = GetChapterRoundComicData(chapterIndex0Based);
        if (data == null || !data.HasBeforeRoundContent())
            return false;

        comicPanelManager.ShowComic(
            onComplete,
            data.backgroundBeforeRound,
            data.GetPanelsBeforeRoundOrNull(),
            data.GetPanelSizesBeforeRoundOrNull(),
            (int)ComicChapterExtensions.GetBeforeRoundForChapter(chapterIndex0Based));
        return true;
    }

    private ChapterRoundComicData GetChapterRoundComicData(int chapterIndex0Based)
    {
        return chapterIndex0Based switch
        {
            1 => comicChapter2,
            2 => comicChapter3,
            3 => comicChapter4,
            _ => null
        };
    }

    private Sprite ResolveChapter1CompleteBackground()
    {
        if (comicBackgroundChapter1Complete != null)
            return comicBackgroundChapter1Complete;
        if (comicBackgroundChapter1RoundBefore != null)
            return comicBackgroundChapter1RoundBefore;
        return comicBackgroundAfterRound3;
    }

    private void ShowGenericChapterOutroComic()
    {
        HideGameUI();
        if (comicPanelManager != null)
        {
            Debug.Log($"Chapter {selectedChapterIndex + 1} complete! Total Surplus Damage: {totalSurplusDamage} — showing outro comic.");
            int outroChapterIndex = Mathf.Min(
                (int)ComicChapter.AfterRound1 + (RoundsPerChapterSession - 1),
                (int)ComicChapter.AfterRound4);
            comicPanelManager.ShowComic(
                EndPlaySessionAndQuit,
                GetComicBackgroundForRound(RoundsPerChapterSession),
                null,
                null,
                outroChapterIndex,
                "To be continued");
        }
        else
        {
            GameOver(true);
            EndPlaySessionAndQuit();
        }
    }

    /// <summary>
    /// Stops play mode in the Editor; requests exit on a built player.
    /// </summary>
    private static void QuitApplicationAfterOutroComic()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    
    /// <summary>
    /// Handle game over (win or lose).
    /// </summary>
    private void GameOver(bool won)
    {
        HideRoundHelp(playClickSound: false);
        if (roundHelpButton != null)
            roundHelpButton.gameObject.SetActive(false);

        if (won)
        {
            Debug.Log($"Game Won! Total Surplus Damage: {totalSurplusDamage}");
            if (gameWinPanel != null)
                gameWinPanel.SetActive(true);
            if (finalDamageText != null)
                finalDamageText.text = $"Total Surplus Damage: {totalSurplusDamage}";
        }
        else
        {
            Debug.Log("Game Over! Too many turns used. Failed to complete all matches in time.");
            totalSurplusDamage -= currentRoundSurplusDamage;
            if (totalSurplusDamage < 0)
                totalSurplusDamage = 0;

            RecordRoundLossAndOverwriteRealtimeRound();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayRoundLost();

            if (roundLostCodexPanel != null)
                ShowRoundLostCodexOffer();
            else if (gameLosePanel != null)
                gameLosePanel.SetActive(true);
        }
        
        // Disable all card interactions
        foreach (var card in setACards)
            card.SetInteractable(false);
        foreach (var card in setBCards)
            card.SetInteractable(false);
    }

    /// <summary>
    /// Out of turns: roll back this round&apos;s surplus from run total, show codex panel so the player can restart only this round.
    /// </summary>
    private void ShowRoundLostCodexOffer()
    {
        _awaitingCodexRewrite = true;
        if (gameLosePanel != null)
            gameLosePanel.SetActive(false);
        HideRoundOnlyUI();

        if (roundLostCodexPanel != null)
            roundLostCodexPanel.SetActive(true);
    }

    /// <summary>
    /// Bound to the &quot;Rewrite the codex&quot; button: restarts the current round only (same round index). Won rounds are unchanged.
    /// </summary>
    public void OnRewriteCodexClicked()
    {
        if (!_awaitingCodexRewrite)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayRoundReplay();

        _awaitingCodexRewrite = false;
        if (roundLostCodexPanel != null)
            roundLostCodexPanel.SetActive(false);

        if (roundHelpButton != null)
            roundHelpButton.gameObject.SetActive(true);

        int roundToReplay = currentRoundIndex;
        StartRound(roundToReplay);
#if FIREBASE_ENABLED && FIREBASE_REALTIME_DATABASE
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.IsLoggedIn)
        {
            SaveGameStateToFirebase();
            SaveCurrentRoundRecordToFirebase("in_progress");
        }
#endif
    }
    
    
    /// <summary>Corruption cap and mana per wave from Chapter Data (safe to call every wave).</summary>
    private void ApplyChapterVitalsFromData()
    {
        if (chapterDataList != null
            && selectedChapterIndex >= 0
            && selectedChapterIndex < chapterDataList.Count
            && chapterDataList[selectedChapterIndex] != null)
        {
            ChapterData chapter = chapterDataList[selectedChapterIndex];
            enemyHealthPerRound = Mathf.Max(1, chapter.corruptionMax);
            maxTurnsPerRound = Mathf.Max(1, chapter.manaMax);
            return;
        }

        enemyHealthPerRound = Mathf.Max(1, enemyHealthPerRound);
        maxTurnsPerRound = Mathf.Max(1, maxTurnsPerRound);
    }

    /// <summary>Background + music once when entering a chapter (not every wave).</summary>
    private void ApplyChapterPresentation()
    {
        if (chapterDataList != null
            && selectedChapterIndex >= 0
            && selectedChapterIndex < chapterDataList.Count
            && chapterDataList[selectedChapterIndex] != null)
        {
            ChapterData chapter = chapterDataList[selectedChapterIndex];
            ApplyChapterVitalsFromData();
            ApplyChapterBackground(chapter.chapterBackgroundSprite);
            ApplyChapterGameplayMusic(chapter.chapterGameplayMusic);
            return;
        }

        ApplyChapterVitalsFromData();
        ApplyChapterBackground(null);
        ApplyChapterGameplayMusic(null);
    }

    /// <summary>
    /// Applies per-chapter corruption, mana, background, and music (used when a full stat refresh is needed).
    /// </summary>
    private void ApplyChapterGameplayStats()
    {
        ApplyChapterPresentation();
    }

    /// <summary>
    /// Sets the in-round gameplay background from the chapter asset (same for all 3 waves).
    /// </summary>
    private void ApplyChapterBackground(Sprite chapterBackgroundSprite)
    {
        if (gameBackgroundImage == null)
            return;

        var image = gameBackgroundImage.GetComponent<Image>();
        if (image == null)
        {
            Debug.LogWarning("[GameManager] GameBackgroundImage has no Image component — cannot apply chapter background.");
            return;
        }

        Sprite sprite = chapterBackgroundSprite != null ? chapterBackgroundSprite : defaultGameplayBackgroundSprite;
        if (sprite != null)
            image.sprite = sprite;
    }

    /// <summary>
    /// Starts gameplay music from the chapter asset (same track for all 3 waves; does not restart if already playing).
    /// </summary>
    private void ApplyChapterGameplayMusic(AudioClip chapterGameplayMusic)
    {
        if (AudioManager.Instance == null)
            return;
        AudioManager.Instance.PlayChapterGameplayMusic(chapterGameplayMusic);
    }

    /// <summary>
    /// Resets corruption and mana at the start of each wave (e.g. Chapter 1 → 80 corruption, 12 mana).
    /// </summary>
    private void ResetWaveVitalsForNewRound()
    {
        ApplyChapterVitalsFromData();
        enemyHealth = enemyHealthPerRound;
        turnCount = 0;
        ResetRoundAnalyticsCounters();
        UpdateInfoDisplay();
    }

    /// <summary>
    /// Updates info panel value text (numbers only; labels live in Unity) and progress bars.
    /// Wave, Corruption, and Mana map to round / enemy health / turns remaining.
    /// </summary>
    private ChapterData GetCurrentChapterData()
    {
        if (chapterDataList == null
            || selectedChapterIndex < 0
            || selectedChapterIndex >= chapterDataList.Count)
            return null;
        return chapterDataList[selectedChapterIndex];
    }

    private void UpdateInfoDisplay()
    {
        ChapterData chapter = GetCurrentChapterData();
        if (chapterTitleText != null)
        {
            if (chapter != null && !string.IsNullOrWhiteSpace(chapter.chapterTitle))
                chapterTitleText.text = chapter.chapterTitle;
            else
                chapterTitleText.text = $"Chapter {selectedChapterIndex + 1}";

            chapterTitleText.color = chapter != null ? chapter.infoPanelTitleColor : Color.white;
            if (chapter != null && chapter.infoPanelTitleFont != null)
                chapterTitleText.font = chapter.infoPanelTitleFont;
        }

        if (chapterNumberText != null)
        {
            int chapterNum = GameChapterConfig.ToChapterNumber1Based(selectedChapterIndex);
            if (chapter != null && chapter.chapterNumber >= 1)
                chapterNum = chapter.chapterNumber;
            chapterNumberText.text = $"CHAPTER {chapterNum}";
        }

        if (roundNumberText != null)
            roundNumberText.text = $"{currentRoundIndex + 1}/{RoundsPerChapterSession}";

        if (roundProgressBarFill != null)
        {
            ConfigureBarFillImage(roundProgressBarFill, Image.FillMethod.Horizontal, 0);
            roundProgressBarFill.fillAmount = (currentRoundIndex + 1) / (float)RoundsPerChapterSession;
        }

        int corruptionRemaining = Mathf.Clamp(enemyHealth, 0, enemyHealthPerRound);
        if (enemyHealthText != null)
            enemyHealthText.text = corruptionRemaining.ToString();

        if (enemyHealthBarFill != null && enemyHealthPerRound > 0)
        {
            ConfigureBarFillImage(enemyHealthBarFill, Image.FillMethod.Horizontal, 0);
            enemyHealthBarFill.fillAmount = (float)corruptionRemaining / enemyHealthPerRound;
        }

        int manaRemaining = Mathf.Max(0, maxTurnsPerRound - turnCount);
        if (turnCountText != null)
            turnCountText.text = manaRemaining.ToString();

        if (turnCountBarFill != null && maxTurnsPerRound > 0)
        {
            // Mana bar uses Fill Origin Right in scene (drains toward the left).
            ConfigureBarFillImage(turnCountBarFill, Image.FillMethod.Horizontal, 1);
            turnCountBarFill.fillAmount = (float)manaRemaining / maxTurnsPerRound;
        }
    }

    /// <summary>fillAmount only affects UI Images with Type = Filled.</summary>
    private static void ConfigureBarFillImage(Image barFill, Image.FillMethod fillMethod, int fillOrigin)
    {
        if (barFill == null)
            return;
        barFill.type = Image.Type.Filled;
        barFill.fillMethod = fillMethod;
        barFill.fillOrigin = fillOrigin;
    }
    
    /// <summary>
    /// Spawn match effect over both matched cards. Effects stay for 3 seconds then are destroyed.
    /// </summary>
    private void SpawnMatchEffect(CardUI cardA, CardUI cardB)
    {
        if (matchEffectPrefab == null)
        {
            Debug.LogWarning("GameManager: Match effect prefab not assigned!");
            return;
        }
        
        // Spawn effect over SET A card
        if (cardA != null)
        {
            GameObject effectA = Instantiate(matchEffectPrefab, cardA.transform);
            // Position effect at center of card
            RectTransform effectRectA = effectA.GetComponent<RectTransform>();
            if (effectRectA != null)
            {
                effectRectA.anchoredPosition = Vector2.zero;
                effectRectA.anchorMin = new Vector2(0.5f, 0.5f);
                effectRectA.anchorMax = new Vector2(0.5f, 0.5f);
                effectRectA.pivot = new Vector2(0.5f, 0.5f);
            }
            // Destroy effect after 3 seconds
            Destroy(effectA, 3f);
        }
        
        // Spawn effect over SET B card
        if (cardB != null)
        {
            GameObject effectB = Instantiate(matchEffectPrefab, cardB.transform);
            // Position effect at center of card
            RectTransform effectRectB = effectB.GetComponent<RectTransform>();
            if (effectRectB != null)
            {
                effectRectB.anchoredPosition = Vector2.zero;
                effectRectB.anchorMin = new Vector2(0.5f, 0.5f);
                effectRectB.anchorMax = new Vector2(0.5f, 0.5f);
                effectRectB.pivot = new Vector2(0.5f, 0.5f);
            }
            // Destroy effect after 3 seconds
            Destroy(effectB, 3f);
        }
    }
    
    /// <summary>
    /// Clear all cards from the scene.
    /// </summary>
    private void ClearCards()
    {
        foreach (var card in setACards)
        {
            if (card != null)
                Destroy(card.gameObject);
        }
        setACards.Clear();
        
        foreach (var card in setBCards)
        {
            if (card != null)
                Destroy(card.gameObject);
        }
        setBCards.Clear();
    }
    
    /// <summary>
    /// Update the user profile image based on selected player class.
    /// Maps the selected class to the corresponding profile sprite.
    /// </summary>
    private void UpdateUserProfileImage()
    {
        if (userProfileImage == null)
        {
            Debug.LogWarning("GameManager: User Profile Image is not assigned!");
            return;
        }
        
        Sprite profileSprite = null;
        
        // Map selected class to corresponding profile sprite
        switch (selectedPlayerClass)
        {
            case PlayerClass.Elves:
                profileSprite = elvesProfileSprite;
                break;
            case PlayerClass.Orcs:
                profileSprite = orcsProfileSprite;
                break;
            case PlayerClass.Dwarfs:
                profileSprite = dwarfsProfileSprite;
                break;
            case PlayerClass.Humans:
                profileSprite = humansProfileSprite;
                break;
            default:
                Debug.LogWarning($"GameManager: Unknown player class: {selectedPlayerClass}");
                break;
        }
        
        // Set the profile sprite
        if (profileSprite != null)
        {
            userProfileImage.sprite = profileSprite;
            Debug.Log($"GameManager: Set user profile to {selectedPlayerClass} sprite.");
        }
        else
        {
            Debug.LogWarning($"GameManager: No profile sprite assigned for {selectedPlayerClass}! Assign it in Inspector.");
        }
    }
    
    /// <summary>
    /// Set the user profile image sprite.
    /// </summary>
    public void SetUserProfileSprite(Sprite sprite)
    {
        if (userProfileImage != null)
        {
            userProfileImage.sprite = sprite;
        }
    }
    
    /// <summary>
    /// Set the enemy profile image sprite.
    /// </summary>
    public void SetEnemyProfileSprite(Sprite sprite)
    {
        if (enemyProfileImage != null)
        {
            enemyProfileImage.sprite = sprite;
        }
    }
    
    /// <summary>
    /// Get the comic background sprite for a specific round.
    /// Round 1 = after class selection, Round 2–3 = after rounds 1–2 (3 rounds total).
    /// </summary>
    private Sprite GetComicBackgroundForRound(int roundNumber)
    {
        switch (roundNumber)
        {
            case 1:
                return comicBackgroundAfterRound1;
            case 2:
                return comicBackgroundAfterRound2;
            case 3:
                return comicBackgroundAfterRound3;
            case 4:
                return comicBackgroundAfterRound4;
            default:
                return comicBackgroundAfterRound1; // Default fallback
        }
    }
    
    /// <summary>
    /// Get the comic background sprite for before class selection (intro comic).
    /// </summary>
    public Sprite GetComicBackgroundBeforeClassSelection()
    {
        return comicBackgroundBeforeClassSelection;
    }
    
    /// <summary>
    /// Get the comic background sprite shown after chapter selection, before legend selection.
    /// </summary>
    public Sprite GetComicBackgroundAfterChapterSelection()
    {
        return comicBackgroundAfterChapterSelection;
    }
    
    /// <summary>Chapter 1 only: comic background after legend selection (before round 1).</summary>
    public Sprite GetComicBackgroundChapter1RoundBefore()
    {
        return comicBackgroundChapter1RoundBefore;
    }
    
    /// <summary>
    /// Get the 6 panel sprites for the comic after chapter selection. Returns null if not set or all empty.
    /// </summary>
    public Sprite[] GetComicAfterChapterPanels()
    {
        if (comicAfterChapterPanels == null || comicAfterChapterPanels.Length < 6) return null;
        for (int i = 0; i < 6; i++)
            if (comicAfterChapterPanels[i] != null) return comicAfterChapterPanels;
        return null;
    }
    
    /// <summary>
    /// Get the 6 panel sizes for the comic after chapter selection. (0,0) means use layout default for that panel.
    /// </summary>
    public Vector2[] GetComicAfterChapterPanelSizes()
    {
        if (comicAfterChapterPanelSizes == null || comicAfterChapterPanelSizes.Length < 6) return null;
        return comicAfterChapterPanelSizes;
    }
    
    /// <summary>Chapter 1 only: panel sprites for Chapter1_RoundBefore comic.</summary>
    public Sprite[] GetComicChapter1RoundBeforePanels()
    {
        if (comicChapter1RoundBeforePanels == null || comicChapter1RoundBeforePanels.Length < 6) return null;
        for (int i = 0; i < 6; i++)
            if (comicChapter1RoundBeforePanels[i] != null) return comicChapter1RoundBeforePanels;
        return null;
    }
    
    /// <summary>Chapter 1 only: panel sizes for Chapter1_RoundBefore comic.</summary>
    public Vector2[] GetComicChapter1RoundBeforePanelSizes()
    {
        if (comicChapter1RoundBeforePanelSizes == null || comicChapter1RoundBeforePanelSizes.Length < 6) return null;
        return comicChapter1RoundBeforePanelSizes;
    }

    public Sprite GetComicBackgroundChapter1Complete() => comicBackgroundChapter1Complete;

    public Sprite[] GetComicChapter1CompletePanels()
    {
        if (comicChapter1CompletePanels == null || comicChapter1CompletePanels.Length < 6) return null;
        for (int i = 0; i < 6; i++)
            if (comicChapter1CompletePanels[i] != null) return comicChapter1CompletePanels;
        return null;
    }

    public Vector2[] GetComicChapter1CompletePanelSizes()
    {
        if (comicChapter1CompletePanelSizes == null || comicChapter1CompletePanelSizes.Length < 6) return null;
        return comicChapter1CompletePanelSizes;
    }
    
    /// <summary>
    /// Update the player-side (SET A) card info display box. Pass null to clear.
    /// </summary>
    private void UpdatePlayerSideCardInfo(CardData data)
    {
        if (playerSideCardInfoText == null) return;
        playerSideCardInfoText.text = data != null ? GetCardDisplayText(data) : "";
    }
    
    /// <summary>
    /// Update the enemy-side (SET B) card info display box. Pass null to clear.
    /// </summary>
    private void UpdateEnemySideCardInfo(CardData data)
    {
        if (enemySideCardInfoText == null) return;
        enemySideCardInfoText.text = data != null ? GetCardDisplayText(data) : "";
    }
    
    /// <summary>
    /// Build display text for a card (element, ATK, description) for the larger info boxes.
    /// </summary>
    private static string GetCardDisplayText(CardData data)
    {
        if (data == null) return "";
        return $"Element: {data.element}\nATK: {data.atk}\n\n{data.description}";
    }
    
    /// <summary>
    /// Per-legend damage multiplier on successful matches only. Humans = 1×; each other class +0.5× in enum order (Elves 1.5×, Orcs 2×, Dwarfs 2.5×).
    /// </summary>
    private static float GetLegendDamageMultiplier(PlayerClass legend)
    {
        switch (legend)
        {
            case PlayerClass.Humans:
                return 1f;
            case PlayerClass.Elves:
                return 1.5f;
            case PlayerClass.Orcs:
                return 2f;
            case PlayerClass.Dwarfs:
                return 2.5f;
            default:
                return 1f;
        }
    }
}

