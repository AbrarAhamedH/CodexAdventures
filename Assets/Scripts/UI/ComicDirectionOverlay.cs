using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Single shared read-order arrows layer for all comics. Place arrow UI once under ComicPanel;
/// chapter folders only swap panel art — arrows are not duplicated per chapter.
/// </summary>
[DisallowMultipleComponent]
public class ComicDirectionOverlay : MonoBehaviour
{
    [Tooltip("Leave empty to auto-collect direct child Graphics (Images) in Hierarchy order.")]
    [SerializeField] private Graphic[] arrows;

    private void Awake()
    {
        EnsureArrowsCollected();
    }

    private void OnValidate()
    {
        if (arrows == null || arrows.Length == 0)
            CollectArrowsFromChildren();
    }

    public void EnsureArrowsCollected()
    {
        if (arrows == null || arrows.Length == 0)
            CollectArrowsFromChildren();
    }

    private void CollectArrowsFromChildren()
    {
        var list = new System.Collections.Generic.List<Graphic>();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            var graphic = child.GetComponent<Graphic>();
            if (graphic != null)
                list.Add(graphic);
        }
        arrows = list.ToArray();
    }

    /// <summary>Show/hide arrows per optional profile. Null profile = keep hierarchy defaults.</summary>
    public void ApplyProfile(ComicDirectionProfile profile)
    {
        EnsureArrowsCollected();
        if (arrows == null || arrows.Length == 0)
            return;

        if (profile == null || profile.arrowEnabled == null || profile.arrowEnabled.Length == 0)
            return;

        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i] == null)
                continue;
            bool visible = i < profile.arrowEnabled.Length && profile.arrowEnabled[i];
            arrows[i].gameObject.SetActive(visible);
        }
    }

    public void SetOverlayActive(bool active)
    {
        gameObject.SetActive(active);
    }

    public int ArrowCount
    {
        get
        {
            EnsureArrowsCollected();
            return arrows != null ? arrows.Length : 0;
        }
    }
}
