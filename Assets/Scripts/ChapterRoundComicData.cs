using UnityEngine;

/// <summary>
/// Per-chapter comic shown before wave 1 and after all 3 waves. Assign on GameManager (Chapters 2–4).
/// </summary>
[System.Serializable]
public class ChapterRoundComicData
{
    private const int PanelCount = 6;

    [Header("Before round (after legend select, before wave 1)")]
    public Sprite backgroundBeforeRound;
    [Tooltip("Panel sprites Panel0–Panel5. Leave empty to use the chapter folder on ComicPanelManager.")]
    public Sprite[] panelsBeforeRound = new Sprite[PanelCount];
    [Tooltip("Optional sizes per panel. (0,0) keeps layout default.")]
    public Vector2[] panelSizesBeforeRound = new Vector2[PanelCount];

    [Header("After round (after all 3 waves cleared)")]
    public Sprite backgroundAfterRound;
    public Sprite[] panelsAfterRound = new Sprite[PanelCount];
    public Vector2[] panelSizesAfterRound = new Vector2[PanelCount];

    public bool HasBeforeRoundContent()
    {
        if (backgroundBeforeRound != null)
            return true;
        return HasAnySprite(panelsBeforeRound);
    }

    public bool HasAfterRoundContent()
    {
        if (backgroundAfterRound != null)
            return true;
        return HasAnySprite(panelsAfterRound);
    }

    public Sprite[] GetPanelsBeforeRoundOrNull()
    {
        return HasAnySprite(panelsBeforeRound) ? panelsBeforeRound : null;
    }

    public Sprite[] GetPanelsAfterRoundOrNull()
    {
        return HasAnySprite(panelsAfterRound) ? panelsAfterRound : null;
    }

    public Vector2[] GetPanelSizesBeforeRoundOrNull()
    {
        return panelSizesBeforeRound != null && panelSizesBeforeRound.Length >= PanelCount
            ? panelSizesBeforeRound
            : null;
    }

    public Vector2[] GetPanelSizesAfterRoundOrNull()
    {
        return panelSizesAfterRound != null && panelSizesAfterRound.Length >= PanelCount
            ? panelSizesAfterRound
            : null;
    }

    private static bool HasAnySprite(Sprite[] panels)
    {
        if (panels == null)
            return false;
        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
                return true;
        }
        return false;
    }
}
