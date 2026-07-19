using UnityEngine;

/// <summary>
/// ScriptableObject that holds data for a single card.
/// Create card assets from this in the Unity Editor.
/// </summary>
[CreateAssetMenu(fileName = "New Card", menuName = "Card Game/Card Data")]
public class CardData : ScriptableObject
{
    [Header("Card Identity")]
    [Tooltip("Unique identifier for matching. Cards with the same MatchID are considered a match.")]
    public int matchID;
    
    [Header("Card Properties")]
    [Tooltip("Element type of the card.")]
    public CardElement element;
    
    [Tooltip("Role type of the card.")]
    public CardRole role;
    
    [Tooltip("Attack value of the card. No HP system in this game.")]
    public int atk;
    
    [Header("Card Description")]
    [Tooltip("Short text description shown on the card.")]
    [TextArea(2, 4)]
    public string description;
    
    [Header("Card Visuals")]
    [Tooltip("Optional: Card frame/background sprite for the front. If null, the CardPrefab's default frame sprite is used.")]
    public Sprite cardFrontSprite;

    [Tooltip("Optional: Card artwork sprite that appears INSIDE the frame. (This is the image you said you'll add later.)")]
    public Sprite cardArtSprite;
    
    [Tooltip("Optional: Element icon sprite. If null, only text is shown.")]
    public Sprite elementIconSprite;
    
    [Tooltip("Optional: Element border sprite. Assign manually per card based on element type.")]
    public Sprite elementBorderSprite;
    
    [Header("Corner Decorations")]
    [Tooltip("Optional: Corner decoration sprites for card corners.")]
    public Sprite cornerTopLeftSprite;
    public Sprite cornerTopRightSprite;
    public Sprite cornerBottomLeftSprite;
    public Sprite cornerBottomRightSprite;
    
    /// <summary>
    /// Gets the elemental multiplier when this card attacks another card.
    /// Advantage: 1.1x, Disadvantage: 0.9x, Neutral: 1.0x
    /// </summary>
    public float GetElementalMultiplierAgainst(CardElement otherElement)
    {
        // Fire beats Earth, Earth beats Wind, Wind beats Water, Water beats Fire
        bool hasAdvantage = (element == CardElement.Fire && otherElement == CardElement.Earth) ||
                           (element == CardElement.Earth && otherElement == CardElement.Wind) ||
                           (element == CardElement.Wind && otherElement == CardElement.Water) ||
                           (element == CardElement.Water && otherElement == CardElement.Fire);
        
        bool hasDisadvantage = (element == CardElement.Fire && otherElement == CardElement.Water) ||
                              (element == CardElement.Earth && otherElement == CardElement.Fire) ||
                              (element == CardElement.Wind && otherElement == CardElement.Earth) ||
                              (element == CardElement.Water && otherElement == CardElement.Wind);
        
        if (hasAdvantage)
            return 1.1f;
        else if (hasDisadvantage)
            return 0.9f;
        else
            return 1.0f;
    }
}




