using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles the auth screen at game start: Sign In and Sign Up using username + password only (no email).
/// Wire this to your AuthPanel and assign the UI references in the Inspector.
/// </summary>
public class AuthUIManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject authPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject signInPanel;
    [SerializeField] private GameObject signUpPanel;

    [Header("Sign In UI")]
    [SerializeField] private TMP_InputField usernameInputSignIn;
    [SerializeField] private TMP_InputField passwordInputSignIn;
    [SerializeField] private TextMeshProUGUI signInStatusText;

    [Header("Sign Up UI")]
    [SerializeField] private TMP_InputField usernameInputSignUp;
    [SerializeField] private TMP_InputField passwordInputSignUp;
    [SerializeField] private TextMeshProUGUI signUpStatusText;

    [Header("Optional")]
    [SerializeField] private GameObject loadingSpinner;
    [Tooltip("Optional. Must match password if assigned.")]
    [SerializeField] private TMP_InputField passwordConfirmSignUp;
    [Tooltip("Optional. Enable when opening sign-up (use if the submit button GameObject is inactive by default).")]
    [SerializeField] private GameObject signUpSubmitButtonRoot;
    [Tooltip("Optional. Wired in Awake; remove duplicate OnClick on the same Button to avoid double submit.")]
    [SerializeField] private Button submitSignInButton;
    [Tooltip("Optional. Wired in Awake; remove duplicate OnClick on the same Button to avoid double submit.")]
    [SerializeField] private Button submitSignUpButton;

    private void Awake()
    {
        if (submitSignInButton != null)
            submitSignInButton.onClick.AddListener(OnSignInClicked);
        if (submitSignUpButton != null)
            submitSignUpButton.onClick.AddListener(OnSignUpClicked);

        if (passwordInputSignIn != null)
            passwordInputSignIn.onSubmit.AddListener(_ => OnSignInClicked());
        if (passwordInputSignUp != null)
            passwordInputSignUp.onSubmit.AddListener(_ => OnSignUpClicked());
    }

    private void Start()
    {
        // Show auth screen, hide main menu, but keep both forms hidden
        if (authPanel != null) authPanel.SetActive(true);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);

        if (signInPanel != null) signInPanel.SetActive(false);
        if (signUpPanel != null) signUpPanel.SetActive(false);

        if (signInStatusText != null) signInStatusText.text = "";
        if (signUpStatusText != null) signUpStatusText.text = "";
    }

    public void ShowSignInPanel()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (signInPanel != null) signInPanel.SetActive(true);
        if (signUpPanel != null) signUpPanel.SetActive(false);
        if (signInStatusText != null) signInStatusText.text = "";
    }

    public void ShowSignUpPanel()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (signInPanel != null) signInPanel.SetActive(false);
        if (signUpPanel != null) signUpPanel.SetActive(true);
        if (signUpStatusText != null) signUpStatusText.text = "";
        if (signUpSubmitButtonRoot != null)
            signUpSubmitButtonRoot.SetActive(true);
    }

    public void OnSignInClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (FirebaseManager.Instance == null)
        {
            SetStatus(signInStatusText, "Firebase is not ready (FirebaseManager missing).", Color.red);
            return;
        }

        string username = usernameInputSignIn != null ? usernameInputSignIn.text.Trim() : "";
        string password = passwordInputSignIn != null ? passwordInputSignIn.text : "";

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            SetStatus(signInStatusText, "Enter username and password.", Color.red);
            return;
        }

        SetStatus(signInStatusText, "Signing in...", Color.yellow);
        if (loadingSpinner != null) loadingSpinner.SetActive(true);

        FirebaseManager.Instance.SignIn(username, password, (success, error) =>
        {
            if (loadingSpinner != null) loadingSpinner.SetActive(false);
            if (success)
            {
                SetStatus(signInStatusText, "Signed in!", Color.green);
                ShowMainMenu();
            }
            else
            {
                SetStatus(signInStatusText, error ?? "Sign in failed.", Color.red);
            }
        });
    }

    public void OnSignUpClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (FirebaseManager.Instance == null)
        {
            SetStatus(signUpStatusText, "Firebase is not ready (FirebaseManager missing).", Color.red);
            return;
        }

        string username = usernameInputSignUp != null ? usernameInputSignUp.text.Trim() : "";
        string password = passwordInputSignUp != null ? passwordInputSignUp.text : "";
        string confirm = passwordConfirmSignUp != null ? passwordConfirmSignUp.text : null;

        string validation = FirebaseManager.ValidateUsername(username);
        if (validation != null)
        {
            SetStatus(signUpStatusText, validation, Color.red);
            return;
        }
        if (string.IsNullOrEmpty(password) || password.Length < 6)
        {
            SetStatus(signUpStatusText, "Password must be at least 6 characters.", Color.red);
            return;
        }
        if (passwordConfirmSignUp != null && password != confirm)
        {
            SetStatus(signUpStatusText, "Passwords do not match.", Color.red);
            return;
        }

        SetStatus(signUpStatusText, "Creating account...", Color.yellow);
        if (loadingSpinner != null) loadingSpinner.SetActive(true);

        FirebaseManager.Instance.SignUp(username, password, (success, error) =>
        {
            if (loadingSpinner != null) loadingSpinner.SetActive(false);
            if (success)
            {
                SetStatus(signUpStatusText, "Account created! Signed in.", Color.green);
                ShowMainMenu();
            }
            else
            {
                SetStatus(signUpStatusText, error ?? "Sign up failed.", Color.red);
            }
        });
    }

    private void ShowMainMenu()
    {
        if (authPanel != null) authPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    private static void SetStatus(TextMeshProUGUI text, string message, Color color)
    {
        if (text != null)
        {
            text.text = message;
            text.color = color;
        }
    }
}
