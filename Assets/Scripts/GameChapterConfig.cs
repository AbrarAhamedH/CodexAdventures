/// <summary>
/// Chapter layout: 4 chapters × 3 rounds each = 12 global battle rounds in Firebase (rounds/1..12).
/// Chapter 2 Round 1 is global round 4, etc.
/// </summary>
public static class GameChapterConfig
{
    public const int ChapterCount = 4;
    public const int RoundsPerChapter = 3;
    public const int TotalGlobalRounds = ChapterCount * RoundsPerChapter;

    /// <summary>1-based global round number for RTDB key and analytics (1..12).</summary>
    public static int ToGlobalRoundNumber(int chapterIndex0Based, int chapterRoundIndex0Based)
    {
        return chapterIndex0Based * RoundsPerChapter + chapterRoundIndex0Based + 1;
    }

    public static void FromGlobalRoundNumber(int globalRoundNumber1Based, out int chapterIndex0Based, out int chapterRoundIndex0Based)
    {
        int zero = globalRoundNumber1Based - 1;
        chapterIndex0Based = zero / RoundsPerChapter;
        chapterRoundIndex0Based = zero % RoundsPerChapter;
    }

    public static int ToChapterNumber1Based(int chapterIndex0Based) => chapterIndex0Based + 1;

    public static int ToChapterRoundNumber1Based(int chapterRoundIndex0Based) => chapterRoundIndex0Based + 1;

    public static bool IsValidChapterIndex(int chapterIndex0Based) =>
        chapterIndex0Based >= 0 && chapterIndex0Based < ChapterCount;

    public static bool IsValidChapterRoundIndex(int chapterRoundIndex0Based) =>
        chapterRoundIndex0Based >= 0 && chapterRoundIndex0Based < RoundsPerChapter;

    public static bool IsValidGlobalRoundNumber(int globalRoundNumber1Based) =>
        globalRoundNumber1Based >= 1 && globalRoundNumber1Based <= TotalGlobalRounds;
}
