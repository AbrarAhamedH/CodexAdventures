using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Which comic chapter is being shown. Used to activate the correct chapter folder and panels.</summary>
public enum ComicChapter
{
    Intro = 0,
    /// <summary>Chapter 1 only: after legend selection, before round 1 (folder: Chapter1_RoundBefore).</summary>
    Chapter1RoundBefore = 1,
    AfterRound1 = 2,
    AfterRound2 = 3,
    AfterRound3 = 4,
    AfterRound4 = 5,
    AfterChapterSelection = 6,
    /// <summary>Chapter 1 only: after all 3 waves in the chapter are cleared.</summary>
    Chapter1Complete = 7,
    Chapter2BeforeRound = 8,
    Chapter2AfterRound = 9,
    Chapter3BeforeRound = 10,
    Chapter3AfterRound = 11,
    Chapter4BeforeRound = 12,
    Chapter4AfterRound = 13
}

public static class ComicChapterExtensions
{
    public const int ContainerCount = 14;

    public static ComicChapter GetBeforeRoundForChapter(int chapterIndex0Based)
    {
        return chapterIndex0Based switch
        {
            0 => ComicChapter.Chapter1RoundBefore,
            1 => ComicChapter.Chapter2BeforeRound,
            2 => ComicChapter.Chapter3BeforeRound,
            3 => ComicChapter.Chapter4BeforeRound,
            _ => ComicChapter.Intro
        };
    }

    public static ComicChapter GetAfterRoundForChapter(int chapterIndex0Based)
    {
        return chapterIndex0Based switch
        {
            0 => ComicChapter.Chapter1Complete,
            1 => ComicChapter.Chapter2AfterRound,
            2 => ComicChapter.Chapter3AfterRound,
            3 => ComicChapter.Chapter4AfterRound,
            _ => ComicChapter.AfterRound3
        };
    }
}

/// <summary>
/// Manages the display of a 6-panel comic page.
/// Panels are arranged in a 3x2 grid (3 top, 3 bottom) filling the entire canvas.
/// Optionally use chapter containers: each container is a folder with TopRowContainer and BottomRowContainer (3+3 panel Images).
/// </summary>
public class ComicPanelManager : MonoBehaviour
{
    [Header("Comic Panel UI")]
    [SerializeField] private GameObject comicPanel; // Main panel that fills the screen
    [Tooltip("Default 6 panel images (used when no chapter containers, or as fallback). Order: top 3, then bottom 3.")]
    [SerializeField] private Image[] comicPanels = new Image[6]; // Array of 6 panel images (top 3, then bottom 3)
    [SerializeField] private Image comicBackground; // Background image for the entire comic page (shared by all 6 panels)
    
    [Header("Chapter Folders (optional)")]
    [Tooltip("14 slots — Intro (0), Ch1 before/complete (1,7), AfterRound1–4 (2–5), AfterChapterSelection (6), Ch2–4 before/after (8–13). Each folder: TopRowContainer + BottomRowContainer.")]
    [SerializeField] private GameObject[] chapterContainers = new GameObject[ComicChapterExtensions.ContainerCount];
    
    [Header("Read-order arrows (shared)")]
    [Tooltip("One overlay under ComicPanel — place arrows once; visible for every comic chapter.")]
    [SerializeField] private ComicDirectionOverlay directionOverlay;
    [Tooltip("Optional per-comic arrow visibility (index = ComicChapter enum). Leave empty to use arrow defaults.")]
    [SerializeField] private ComicDirectionProfile[] directionProfilesByChapter = new ComicDirectionProfile[ComicChapterExtensions.ContainerCount];

    [Header("Continue Button")]
    [SerializeField] private Button continueButton; // Button to proceed after viewing comic
    
    [Header("Profile Images (Hide During Comic)")]
    [Tooltip("User profile image. Will be hidden when comic is shown, shown when comic is hidden.")]
    [SerializeField] private Image userProfileImage;
    [Tooltip("Enemy profile image. Will be hidden when comic is shown, shown when comic is hidden.")]
    [SerializeField] private Image enemyProfileImage;
    
    [Header("Profile Borders (Hide During Comic)")]
    [Tooltip("User profile border. Will be hidden when comic is shown, shown when comic is hidden.")]
    [SerializeField] private GameObject userProfileBorder;
    [Tooltip("Enemy profile border. Will be hidden when comic is shown, shown when comic is hidden.")]
    [SerializeField] private GameObject enemyProfileBorder;
    
    [Header("Panel Layout")]
    [Tooltip("Spacing between panels in pixels")]
    [SerializeField] private float panelSpacing = 5f;
    
    private System.Action onComicComplete; // Callback when comic is dismissed
    private Image[] currentPanels; // The 6 panels used for the current show (from comicPanels or resolved from chapter container)
    private string _continueCaptionDefault = "Continue";
    
    private void Awake()
    {
        // Hide comic panel initially
        if (comicPanel != null)
        {
            comicPanel.SetActive(false);
        }
        
        // Chapter folders: keep all inactive until ShowComic activates one (or use default comicPanels)
        SetActiveChapterContainer(-1);
        
        // Setup continue button
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
            _continueCaptionDefault = ReadContinueButtonCaption();
        }
    }
    
    private string ReadContinueButtonCaption()
    {
        if (continueButton == null) return "Continue";
        var tmp = continueButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null) return string.IsNullOrEmpty(tmp.text) ? "Continue" : tmp.text;
        var leg = continueButton.GetComponentInChildren<Text>(true);
        return leg != null && !string.IsNullOrEmpty(leg.text) ? leg.text : "Continue";
    }
    
    private void ApplyContinueButtonCaption(string caption)
    {
        if (continueButton == null || string.IsNullOrEmpty(caption)) return;
        var tmp = continueButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.text = caption;
            return;
        }
        var leg = continueButton.GetComponentInChildren<Text>(true);
        if (leg != null)
            leg.text = caption;
    }
    
    /// <summary>
    /// Show the comic panel with optional callback when dismissed.
    /// Optionally set background sprite, per-panel sprites, per-panel sizes, and which chapter folder to use.
    /// panelSprites: array of 6 sprites for panels 0-5; if null or shorter, panel images are left as-is.
    /// panelSizes: array of 6 Vector2 (x=width, y=height); (0,0) = keep layout default for that panel.
    /// chapterIndex: ComicChapter enum (see ComicChapter / ComicChapterExtensions). Use -1 for default panels only.
    /// continueButtonText: if set, replaces the Continue button label for this comic only (restored when the comic is hidden).
    /// </summary>
    public void ShowComic(System.Action onComplete = null, Sprite backgroundSprite = null, Sprite[] panelSprites = null, Vector2[] panelSizes = null, int chapterIndex = -1, string continueButtonText = null)
    {
        onComicComplete = onComplete;
        
        ApplyContinueButtonCaption(string.IsNullOrEmpty(continueButtonText) ? _continueCaptionDefault : continueButtonText);
        
        // Resolve which 6 panels to use: from chapter container or default comicPanels
        int layoutContainerIndex = ResolveLayoutContainerIndex(chapterIndex);
        if (layoutContainerIndex >= 0 && chapterContainers != null
            && layoutContainerIndex < chapterContainers.Length
            && chapterContainers[layoutContainerIndex] != null)
        {
            SetActiveChapterContainer(layoutContainerIndex);
            currentPanels = ResolvePanelsFromChapterContainer(chapterContainers[layoutContainerIndex]);
            if (currentPanels == null)
                currentPanels = comicPanels;
        }
        else
        {
            SetActiveChapterContainer(-1);
            currentPanels = comicPanels;
            // Default comicPanels live under Chapter_Intro (container 0); keep it active when used.
            EnsureDefaultComicPanelsVisible();
        }
        
        // Hide profile images and borders when showing comic
        HideProfiles();
        
        // Set background if provided
        if (backgroundSprite != null && comicBackground != null)
        {
            comicBackground.sprite = backgroundSprite;
            comicBackground.gameObject.SetActive(true);
        }
        
        // Set panel images for this chapter if provided (e.g. Chapter 2)
        if (panelSprites != null && panelSprites.Length >= 6 && currentPanels != null)
        {
            for (int i = 0; i < 6; i++)
                SetPanelImage(i, panelSprites[i]);
        }
        
        // Set panel sizes for this chapter if provided (e.g. Chapter 2); (0,0) = don't override
        if (panelSizes != null && panelSizes.Length >= 6 && currentPanels != null)
        {
            for (int i = 0; i < 6; i++)
                SetPanelSize(i, panelSizes[i]);
        }
        
        if (comicPanel != null)
        {
            comicPanel.SetActive(true);
        }
        
        // Ensure continue button is visible
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
        }

        ApplyDirectionOverlay(chapterIndex);
    }

    private void ApplyDirectionOverlay(int chapterIndex)
    {
        if (directionOverlay == null)
        {
            directionOverlay = comicPanel != null
                ? comicPanel.GetComponentInChildren<ComicDirectionOverlay>(true)
                : null;
        }

        if (directionOverlay == null)
            return;

        directionOverlay.SetOverlayActive(true);
        ComicDirectionProfile profile = GetDirectionProfile(chapterIndex);
        directionOverlay.ApplyProfile(profile);
    }

    private ComicDirectionProfile GetDirectionProfile(int chapterIndex)
    {
        if (directionProfilesByChapter == null || chapterIndex < 0 || chapterIndex >= directionProfilesByChapter.Length)
            return null;
        return directionProfilesByChapter[chapterIndex];
    }
    
    /// <summary>
    /// Picks which chapter folder to activate. Ch2–4 after-round slots (9,11,13) often share the
    /// before-round folder (8,10,12) when no dedicated after folder is assigned in the Inspector.
    /// </summary>
    private int ResolveLayoutContainerIndex(int chapterIndex)
    {
        if (chapterContainers == null || chapterIndex < 0 || chapterIndex >= chapterContainers.Length)
            return chapterIndex;

        if (chapterContainers[chapterIndex] != null)
            return chapterIndex;

        // Paired before-round folder for Ch2–4 after-round comics (enum 9↔8, 11↔10, 13↔12).
        if (chapterIndex >= (int)ComicChapter.Chapter2AfterRound
            && chapterIndex <= (int)ComicChapter.Chapter4AfterRound)
        {
            int beforeIndex = chapterIndex - 1;
            if (beforeIndex >= 0 && beforeIndex < chapterContainers.Length && chapterContainers[beforeIndex] != null)
                return beforeIndex;
        }

        return chapterIndex;
    }

    private void EnsureDefaultComicPanelsVisible()
    {
        if (chapterContainers == null || chapterContainers.Length == 0 || chapterContainers[0] == null)
            return;
        if (comicPanels == null || comicPanels.Length == 0 || comicPanels[0] == null)
            return;

        Transform panelRoot = comicPanels[0].transform;
        Transform introRoot = chapterContainers[0].transform;
        if (panelRoot != null && introRoot != null && panelRoot.IsChildOf(introRoot))
            chapterContainers[0].SetActive(true);
    }

    /// <summary>Activate only the given chapter container (0-5), deactivate all others. -1 = deactivate all.</summary>
    private void SetActiveChapterContainer(int activeIndex)
    {
        if (chapterContainers == null) return;
        for (int i = 0; i < chapterContainers.Length; i++)
        {
            if (chapterContainers[i] != null)
                chapterContainers[i].SetActive(i == activeIndex);
        }
    }
    
    /// <summary>Expects container with 2 children: top row (3 Images), bottom row (3 Images). Returns 6 Images or null.</summary>
    private Image[] ResolvePanelsFromChapterContainer(GameObject container)
    {
        if (container == null || container.transform.childCount < 2) return null;
        Transform top = container.transform.GetChild(0);
        Transform bottom = container.transform.GetChild(1);
        if (top.childCount < 3 || bottom.childCount < 3) return null;
        var panels = new Image[6];
        for (int i = 0; i < 3; i++)
        {
            panels[i] = top.GetChild(i).GetComponent<Image>();
            if (panels[i] == null) return null;
        }
        for (int i = 0; i < 3; i++)
        {
            panels[3 + i] = bottom.GetChild(i).GetComponent<Image>();
            if (panels[3 + i] == null) return null;
        }
        return panels;
    }
    
    /// <summary>
    /// Set the background sprite for the comic page.
    /// All 6 panels share this common background.
    /// </summary>
    public void SetComicBackground(Sprite backgroundSprite)
    {
        if (comicBackground != null)
        {
            comicBackground.sprite = backgroundSprite;
            if (backgroundSprite != null)
            {
                comicBackground.gameObject.SetActive(true);
            }
        }
        else
        {
            Debug.LogWarning("ComicPanelManager: Comic Background Image is not assigned in Inspector!");
        }
    }
    
    /// <summary>
    /// Hide the comic panel.
    /// Shows profile images and borders again (they should be visible during rounds).
    /// </summary>
    public void HideComic()
    {
        if (comicPanel != null)
            comicPanel.SetActive(false);

        SetActiveChapterContainer(-1);
        if (directionOverlay != null)
            directionOverlay.SetOverlayActive(false);

        ApplyContinueButtonCaption(_continueCaptionDefault);
    }
    
    /// <summary>
    /// Hide profile images and borders (called when showing comic).
    /// Profiles should not be visible during comic panels.
    /// </summary>
    private void HideProfiles()
    {
        // Hide user profile image
        if (userProfileImage != null)
        {
            userProfileImage.gameObject.SetActive(false);
        }
        
        // Hide enemy profile image
        if (enemyProfileImage != null)
        {
            enemyProfileImage.gameObject.SetActive(false);
        }
        
        // Hide user profile border
        if (userProfileBorder != null)
        {
            userProfileBorder.SetActive(false);
        }
        
        // Hide enemy profile border
        if (enemyProfileBorder != null)
        {
            enemyProfileBorder.SetActive(false);
        }
    }
    
    /// <summary>
    /// Show profile images and borders (called when hiding comic, going into rounds).
    /// Profiles should be visible during rounds, so we show them when comic is dismissed.
    /// </summary>
    private void ShowProfiles()
    {
        // Show user profile image
        if (userProfileImage != null)
        {
            userProfileImage.gameObject.SetActive(true);
            // Also ensure the parent is active
            if (userProfileImage.transform.parent != null)
                userProfileImage.transform.parent.gameObject.SetActive(true);
        }
        
        // Show enemy profile image
        if (enemyProfileImage != null)
        {
            enemyProfileImage.gameObject.SetActive(true);
            // Also ensure the parent is active
            if (enemyProfileImage.transform.parent != null)
                enemyProfileImage.transform.parent.gameObject.SetActive(true);
        }
        
        // Show user profile border
        if (userProfileBorder != null)
        {
            userProfileBorder.SetActive(true);
        }
        
        // Show enemy profile border
        if (enemyProfileBorder != null)
        {
            enemyProfileBorder.SetActive(true);
        }
    }
    
    /// <summary>
    /// Set the size for a specific panel (0-5). Uses LayoutElement so layout groups respect it.
    /// size.x = width, size.y = height; (0,0) means leave that dimension to the layout.
    /// </summary>
    public void SetPanelSize(int panelIndex, Vector2 size)
    {
        Image[] panels = currentPanels != null ? currentPanels : comicPanels;
        if (panels == null || panelIndex < 0 || panelIndex >= panels.Length || panels[panelIndex] == null) return;
        var rt = panels[panelIndex].GetComponent<RectTransform>();
        if (rt == null) return;
        var le = rt.gameObject.GetComponent<LayoutElement>();
        if (le == null)
            le = rt.gameObject.AddComponent<LayoutElement>();
        if (size.x > 0) le.preferredWidth = size.x;
        if (size.y > 0) le.preferredHeight = size.y;
    }
    
    /// <summary>
    /// Set the image for a specific panel (0-5).
    /// Panel 0-2 are top row, Panel 3-5 are bottom row.
    /// </summary>
    public void SetPanelImage(int panelIndex, Sprite sprite)
    {
        Image[] panels = currentPanels != null ? currentPanels : comicPanels;
        if (panels == null) return;
        if (panelIndex >= 0 && panelIndex < panels.Length && panels[panelIndex] != null)
        {
            panels[panelIndex].sprite = sprite;
            panels[panelIndex].gameObject.SetActive(sprite != null);
        }
        else
        {
            Debug.LogWarning($"ComicPanelManager: Invalid panel index {panelIndex} or panel is null.");
        }
    }
    
    /// <summary>
    /// Get a specific panel image component (uses current chapter's panels when set).
    /// </summary>
    public Image GetPanelImage(int panelIndex)
    {
        Image[] panels = currentPanels != null ? currentPanels : comicPanels;
        if (panels == null || panelIndex < 0 || panelIndex >= panels.Length) return null;
        return panels[panelIndex];
    }
    
    /// <summary>
    /// Called when continue button is clicked.
    /// </summary>
    private void OnContinueClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIButtonClick();

        System.Action callback = onComicComplete;
        onComicComplete = null;
        HideComic();

        // Defer so comic UI teardown and gameplay setup don't run in the same frame (build-safe).
        if (callback != null)
            StartCoroutine(InvokeComicCompleteNextFrame(callback));
    }

    private static IEnumerator InvokeComicCompleteNextFrame(System.Action callback)
    {
        yield return null;
        callback?.Invoke();
    }
    
    /// <summary>
    /// Check if comic panel is currently visible.
    /// </summary>
    public bool IsComicVisible()
    {
        return comicPanel != null && comicPanel.activeSelf;
    }
}


