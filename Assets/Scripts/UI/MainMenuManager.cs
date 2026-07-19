using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Manages the main menu, chapter selection, and class selection UI.
/// Flow: Main Menu → (intro comic) → Chapter Selection → (chapter comic) → Class Selection → (Chapter 1 round-before comic only) → Game Start
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject chapterSelectionPanel;
    [SerializeField] private GameObject classSelectionPanel;
    [SerializeField] private GameObject loadSelectionPanel;
    
    [Header("Main Menu Buttons")]
    [SerializeField] private Button playButton;
    
    [Header("Chapter Selection")]
    [SerializeField] private TextMeshProUGUI chapterSelectionTitleText;
    [SerializeField] private Button chapter1Button;
    [SerializeField] private Button chapter2Button;
    [SerializeField] private Button chapter3Button;
    [SerializeField] private Button chapter4Button;
    
    [Header("Load Selection Buttons")]
    [SerializeField] private Button loadRound1Button;
    [SerializeField] private Button loadRound2Button;
    [SerializeField] private Button loadRound3Button;
    
    [Header("Load Selection Text")]
    [SerializeField] private TextMeshProUGUI loadSelectionTitleText;
    
    [Header("Class Selection Buttons")]
    [SerializeField] private Button elvesButton;
    [SerializeField] private Button orcsButton;
    [SerializeField] private Button dwarfsButton;
    [SerializeField] private Button humansButton;
    
    [Header("Class Selection Text")]
    [SerializeField] private TextMeshProUGUI classSelectionTitleText;

    [Header("Class Selection Help (optional)")]
    [SerializeField] private Button classHelpButton;
    [SerializeField] private GameObject classHelpPanel;
    [Tooltip("Help copy is authored on ClassHelpText in the Unity Editor; code only opens/closes the panel.")]
    [SerializeField] private Button classHelpCloseButton;
    
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private ComicPanelManager comicPanelManager;
    
    private PlayerClass selectedClass;
    private int selectedChapterIndex;
    
    private void OnEnable()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMainMenuMusic();
    }
    
    private void Start()
    {
        ValidateChapterSelectionSetup();
        ShowMainMenu();
        
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayButtonClicked);
        
        if (chapter1Button != null)
            chapter1Button.onClick.AddListener(() => OnChapterSelected(0));
        if (chapter2Button != null)
            chapter2Button.onClick.AddListener(() => OnChapterSelected(1));
        if (chapter3Button != null)
            chapter3Button.onClick.AddListener(() => OnChapterSelected(2));
        if (chapter4Button != null)
            chapter4Button.onClick.AddListener(() => OnChapterSelected(3));

        SetupChapterButtonHoverAudio(chapter1Button, 0);
        SetupChapterButtonHoverAudio(chapter2Button, 1);
        SetupChapterButtonHoverAudio(chapter3Button, 2);
        SetupChapterButtonHoverAudio(chapter4Button, 3);
        
        if (elvesButton != null)
            elvesButton.onClick.AddListener(() => OnClassSelected(PlayerClass.Elves));
        if (orcsButton != null)
            orcsButton.onClick.AddListener(() => OnClassSelected(PlayerClass.Orcs));
        if (dwarfsButton != null)
            dwarfsButton.onClick.AddListener(() => OnClassSelected(PlayerClass.Dwarfs));
        if (humansButton != null)
            humansButton.onClick.AddListener(() => OnClassSelected(PlayerClass.Humans));

        if (classHelpPanel != null)
            classHelpPanel.SetActive(false);
        if (classHelpButton != null)
            classHelpButton.onClick.AddListener(() => ShowClassHelp());
        if (classHelpCloseButton != null)
            classHelpCloseButton.onClick.AddListener(() => HideClassHelp());
        
        if (loadRound1Button != null)
            loadRound1Button.onClick.AddListener(() => OnLoadRoundSelected(0));
        if (loadRound2Button != null)
            loadRound2Button.onClick.AddListener(() => OnLoadRoundSelected(1));
        if (loadRound3Button != null)
            loadRound3Button.onClick.AddListener(() => OnLoadRoundSelected(2));
    }

    private void ValidateChapterSelectionSetup()
    {
        if (chapterSelectionPanel == null)
            Debug.LogError("[MainMenuManager] Assign Chapter Selection Panel in the Inspector (create it in Unity under Canvas).");
        if (chapter1Button == null || chapter2Button == null || chapter3Button == null || chapter4Button == null)
            Debug.LogError("[MainMenuManager] Assign all four chapter buttons in the Inspector.");
    }

    /// <summary>Chapter hover audio: plays while pointer is on a button; stops on exit or after a chapter is chosen.</summary>
    private void SetupChapterButtonHoverAudio(Button button, int chapterIndex0Based)
    {
        if (button == null)
            return;

        var trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = button.gameObject.AddComponent<EventTrigger>();

        int index = chapterIndex0Based;

        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => OnChapterButtonHovered(index));
        trigger.triggers.Add(enter);

        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => OnChapterButtonHoverEnded());
        trigger.triggers.Add(exit);
    }

    private void OnChapterButtonHovered(int chapterIndex0Based)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayChapterButtonHover(chapterIndex0Based);
    }

    private void OnChapterButtonHoverEnded()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopChapterButtonHover();
    }

    private void StopChapterSelectionHoverAudio()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopChapterButtonHover();
            AudioManager.Instance.SetChapterSelectionHoverAudioEnabled(false);
        }
    }
    
    private void ShowMainMenu()
    {
        SetPanelActive(mainMenuPanel, true);
        SetPanelActive(chapterSelectionPanel, false);
        SetPanelActive(classSelectionPanel, false);
        SetPanelActive(loadSelectionPanel, false);
        
        if (gameManager != null)
            gameManager.HideRoundOnlyUI();
        
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMainMenuMusic();
    }
    
    private void ShowChapterSelection()
    {
        if (chapterSelectionPanel == null)
        {
            Debug.LogError("[MainMenuManager] Cannot show chapter selection — panel not assigned.");
            return;
        }

        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(chapterSelectionPanel, true);
        SetPanelActive(classSelectionPanel, false);
        SetPanelActive(loadSelectionPanel, false);
        
        if (gameManager != null)
            gameManager.HideRoundOnlyUI();
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetChapterSelectionHoverAudioEnabled(true);
            AudioManager.Instance.PlayClassSelectionMusic();
        }
    }
    
    private void ShowClassSelection()
    {
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(chapterSelectionPanel, false);
        SetPanelActive(classSelectionPanel, true);
        SetPanelActive(loadSelectionPanel, false);
        
        if (gameManager != null)
            gameManager.HideRoundOnlyUI();
        
        if (selectedChapterIndex == 0)
            ShowClassHelp(playClickSound: false);
        else if (classHelpPanel != null)
            classHelpPanel.SetActive(false);
        
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClassSelectionMusic();
    }
    
    private void ShowLoadSelection()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(chapterSelectionPanel, false);
        SetPanelActive(classSelectionPanel, false);
        SetPanelActive(loadSelectionPanel, true);
        
        if (gameManager != null)
            gameManager.HideRoundOnlyUI();
        
        if (loadSelectionTitleText != null)
            loadSelectionTitleText.text = $"Chapter {selectedChapterIndex + 1} — Select Round to Load";
    }
    
    private void HideAllMenus()
    {
        StopChapterSelectionHoverAudio();
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(chapterSelectionPanel, false);
        SetPanelActive(classSelectionPanel, false);
        SetPanelActive(loadSelectionPanel, false);
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }
    
    private void OnPlayButtonClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();

        if (gameManager != null)
            gameManager.BeginPlaySession();

        if (comicPanelManager != null && gameManager != null)
        {
            Sprite introBackground = gameManager.GetComicBackgroundBeforeClassSelection();
            if (introBackground != null)
            {
                HideAllMenus();
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayComicChapter1Music();
                comicPanelManager.ShowComic(() => ShowChapterSelection(), introBackground, null, null, (int)ComicChapter.Intro);
                return;
            }
        }

        ShowChapterSelection();
    }

    private void OnChapterSelected(int chapterIndex0Based)
    {
        if (!GameChapterConfig.IsValidChapterIndex(chapterIndex0Based))
            return;

        StopChapterSelectionHoverAudio();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();

        selectedChapterIndex = chapterIndex0Based;
        Debug.Log($"Selected chapter: {chapterIndex0Based + 1} (global battles {GameChapterConfig.ToGlobalRoundNumber(chapterIndex0Based, 0)}–{GameChapterConfig.ToGlobalRoundNumber(chapterIndex0Based, GameChapterConfig.RoundsPerChapter - 1)})");

        HideAllMenus();

        if (comicPanelManager != null && gameManager != null)
        {
            Sprite backgroundSprite = gameManager.GetComicBackgroundAfterChapterSelection();
            if (backgroundSprite != null)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayComicAfterChapterSelectionMusic();
                comicPanelManager.ShowComic(
                    () => ShowClassSelection(),
                    backgroundSprite,
                    gameManager.GetComicAfterChapterPanels(),
                    gameManager.GetComicAfterChapterPanelSizes(),
                    (int)ComicChapter.AfterChapterSelection);
                return;
            }
        }

        ShowClassSelection();
    }
    
    private void OnLoadRoundSelected(int chapterRoundIndex)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        Debug.Log($"Loading Chapter {selectedChapterIndex + 1} Round {chapterRoundIndex + 1}");
        
        HideAllMenus();
        
        if (gameManager != null)
            gameManager.LoadGame(chapterRoundIndex, selectedChapterIndex);
        else
            Debug.LogError("MainMenuManager: GameManager reference is not assigned!");
    }
    
    private void OnClassSelected(PlayerClass playerClass)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        selectedClass = playerClass;
        Debug.Log($"Selected class: {playerClass} for Chapter {selectedChapterIndex + 1}");
        
        HideAllMenus();
        HideClassHelp(playClickSound: false);

        if (gameManager != null
            && gameManager.TryShowBeforeRoundComic(
                selectedChapterIndex,
                () =>
                {
                    if (gameManager != null)
                        gameManager.StartGame(selectedClass, selectedChapterIndex);
                    else
                        Debug.LogError("MainMenuManager: GameManager reference is not assigned!");
                }))
        {
            return;
        }

        if (gameManager != null)
            gameManager.StartGame(selectedClass, selectedChapterIndex);
        else
            Debug.LogError("MainMenuManager: GameManager reference is not assigned!");
    }

    public void ShowClassHelp(bool playClickSound = true)
    {
        if (playClickSound && AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (classHelpPanel != null)
            classHelpPanel.SetActive(true);
    }

    public void HideClassHelp(bool playClickSound = true)
    {
        if (playClickSound && AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();
        if (classHelpPanel != null)
            classHelpPanel.SetActive(false);
    }
    
    public PlayerClass GetSelectedClass() => selectedClass;

    public int GetSelectedChapterIndex() => selectedChapterIndex;
}
