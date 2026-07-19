using TMPro;
using UnityEngine;

/// <summary>/// One playable chapter: three rounds of unique card content (same rules, different CardData / RoundData).
/// Assign four Chapter Data assets on GameManager (index 0 = Chapter 1, etc.).
/// </summary>
[CreateAssetMenu(fileName = "ChapterData", menuName = "Card Game/Chapter Data")]
public class ChapterData : ScriptableObject
{
    [Header("Chapter Info")]
    [Tooltip("Shown in the info panel Chapter Name text (e.g. WhisperWood for Chapter 2).")]
    public string chapterTitle = "Chapter 1";

    [Header("Info panel — chapter title style")]
    [Tooltip("Color for the chapter name on the in-game info panel.")]
    public Color infoPanelTitleColor = Color.white;
    [Tooltip("Optional font for the chapter name. Leave empty to keep the TextMeshPro default on the object.")]
    public TMP_FontAsset infoPanelTitleFont;

    [Tooltip("1-based chapter number for reference (should match slot on GameManager: 1..4).")]
    [Range(1, GameChapterConfig.ChapterCount)]
    public int chapterNumber = 1;

    [Header("Rounds (3 per chapter)")]
    [Tooltip("In-chapter round 1 — global battle index depends on chapter (Ch1=R1, Ch2=R4, …).")]
    public RoundData round1;
    [Tooltip("In-chapter round 2.")]
    public RoundData round2;
    [Tooltip("In-chapter round 3.")]
    public RoundData round3;

    [Header("Info panel (Corruption / Mana)")]
    [Tooltip("Starting corruption per wave (shown as Corruption value; also enemy health cap).")]
    public int corruptionMax = 100;
    [Tooltip("Starting mana per wave (max turns / mana shown in HUD).")]
    public int manaMax = 10;

    [Header("Optional chapter visuals")]
    [Tooltip("Gameplay background for all 3 waves in this chapter (same sprite every wave).")]
    public Sprite chapterBackgroundSprite;
    [Tooltip("Gameplay music for all 3 waves in this chapter (same track every wave).")]
    public AudioClip chapterGameplayMusic;
    [Tooltip("If set, used as enemy portrait for all rounds in this chapter.")]
    public Sprite enemyProfileSprite;

    /// <summary>Round index 0..2 within this chapter.</summary>
    public RoundData GetRound(int roundIndex0Based)
    {
        return roundIndex0Based switch
        {
            0 => round1,
            1 => round2,
            2 => round3,
            _ => null
        };
    }

    public bool HasAllRoundsAssigned =>
        round1 != null && round2 != null && round3 != null;

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(chapterTitle))
            chapterTitle = $"Chapter {chapterNumber}";
    }
}
