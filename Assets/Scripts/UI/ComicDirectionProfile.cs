using UnityEngine;

/// <summary>
/// Optional per-comic read order: which shared arrows are visible (index 0 = first arrow child, etc.).
/// Leave Arrow Enabled empty to use each arrow's default active state from the hierarchy.
/// </summary>
[CreateAssetMenu(fileName = "ComicDirectionProfile", menuName = "Card Game/Comic Direction Profile")]
public class ComicDirectionProfile : ScriptableObject
{
    [Tooltip("One entry per arrow on the shared ComicDirectionArrows overlay (top-to-bottom in Hierarchy).")]
    public bool[] arrowEnabled = new bool[0];
}
