using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI component for a single card.
/// Handles display and interaction for both SET A and SET B cards.
/// </summary>
public class CardUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button cardButton;
    [SerializeField] private Image cardImage;
    [SerializeField] private TextMeshProUGUI elementText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    
    // Optional fields (not displayed, but kept for potential future use)
    [SerializeField] private TextMeshProUGUI roleText;
    [SerializeField] private TextMeshProUGUI atkText;
    
    [Header("Card Visuals")]
    [SerializeField] private Image cardArtImage; // For card artwork/illustration
    [SerializeField] private Image elementIconImage; // For element icon
    [Tooltip("Common border frame for all cards (same sprite on every card). Assign in prefab.")]
    [SerializeField] private Image commonBorderImage;
    [SerializeField] private Image cardBorderImage; // For element-specific border (assigned manually in CardData)
    [SerializeField] private Image descriptionBackgroundImage; // Background behind description text for readability
    
    [Header("Corner Decorations")]
    [SerializeField] private Image cornerTopLeftImage;
    [SerializeField] private Image cornerTopRightImage;
    [SerializeField] private Image cornerBottomLeftImage;
    [SerializeField] private Image cornerBottomRightImage;
    
    [Header("Card Back (face-down)")]
    [Tooltip("Background image for the card back. Shown when card is face-down (SET B).")]
    [SerializeField] private Image backImage;
    [Tooltip("Optional: Border/frame on the card back. Assign in prefab; drawn on top of back background.")]
    [SerializeField] private Image backBorderImage;
    [Tooltip("Optional: Icon in the center of the card back. Assign in prefab.")]
    [SerializeField] private Image backIconImage;
    [Header("Card State")]
    [Tooltip("Optional: Image shown when card is selected (e.g. outline or highlight).")]
    [SerializeField] private Image selectionHighlight;
    
    private CardData cardData;
    private bool isRevealed = false;
    private bool isSetA = false;
    
    // Events
    public System.Action<CardUI> OnCardClicked;
    
    private void Awake()
    {
        if (cardButton == null)
            cardButton = GetComponent<Button>();
            
        cardButton.onClick.AddListener(HandleCardClick);
    }
    
    /// <summary>
    /// Initialize the card with data and set type (SET A or SET B).
    /// </summary>
    public void Initialize(CardData data, bool isSetA)
    {
        cardData = data;
        this.isSetA = isSetA;
        // SET A (player): always front, no card back. SET B (enemy): start with back, reveal on click.
        isRevealed = isSetA;
        
        UpdateDisplay();
    }
    
    /// <summary>
    /// Reveal the card (used for SET B cards).
    /// </summary>
    public void Reveal()
    {
        isRevealed = true;
        UpdateDisplay();
    }
    
    /// <summary>
    /// Hide the card (flip back down). Only SET B (enemy) cards can be hidden; SET A has no back.
    /// </summary>
    public void Hide()
    {
        if (isSetA)
            return; // SET A (player) has no card back, cannot hide
        isRevealed = false;
        UpdateDisplay();
    }
    
    /// <summary>
    /// Check if this card is currently revealed.
    /// </summary>
    public bool IsRevealed()
    {
        return isRevealed;
    }
    
    /// <summary>
    /// Get the card data.
    /// </summary>
    public CardData GetCardData()
    {
        return cardData;
    }
    
    /// <summary>
    /// Enable or disable card interaction.
    /// </summary>
    public void SetInteractable(bool interactable)
    {
        cardButton.interactable = interactable;
    }
    
    /// <summary>
    /// Show or hide the selection highlight (e.g. outline) when this card is selected.
    /// </summary>
    public void SetSelected(bool selected)
    {
        if (selectionHighlight != null)
        {
            selectionHighlight.gameObject.SetActive(selected);
        }
    }
    
    
    private void HandleCardClick()
    {
        if (AudioManager.Instance != null)
        {
            if (isSetA)
                AudioManager.Instance.PlayPlayerCardClick();
            else
                AudioManager.Instance.PlayEnemyCardClick();
        }
        if (OnCardClicked != null)
            OnCardClicked.Invoke(this);
    }
    
    /// <summary>
    /// Hides all card back elements (background, icon, border) so they only appear on the back side of SET B.
    /// Call when showing the card front so the prefab's back elements don't show on the front.
    /// </summary>
    private void HideCardBackElements()
    {
        if (backImage != null) backImage.gameObject.SetActive(false);
        if (backIconImage != null) backIconImage.gameObject.SetActive(false);
        if (backBorderImage != null) backBorderImage.gameObject.SetActive(false);
        Transform t = transform;
        if (t.Find("BackImage") is Transform b) b.gameObject.SetActive(false);
        if (t.Find("BackIconImage") is Transform i) i.gameObject.SetActive(false);
        if (t.Find("BackBorderImage") is Transform r) r.gameObject.SetActive(false);
    }
    
    /// <summary>
    /// Ensures description text is drawn on top of the description background.
    /// In the prefab the background can be a child of the text GameObject, which draws the background on top and hides the text.
    /// Reparent the background to the card root and set sibling order so background is behind, text in front.
    /// </summary>
    private void EnsureDescriptionTextOnTop()
    {
        if (descriptionText == null || descriptionBackgroundImage == null) return;
        
        Transform cardRoot = descriptionText.transform.parent;
        if (cardRoot == null) return;
        
        // If background is a child of the text object, it draws on top and hides the text. Make them siblings with correct order.
        if (descriptionBackgroundImage.transform.parent == descriptionText.transform)
        {
            int textIndex = descriptionText.transform.GetSiblingIndex();
            descriptionBackgroundImage.transform.SetParent(cardRoot, true);
            descriptionBackgroundImage.transform.SetSiblingIndex(textIndex);
            descriptionText.transform.SetSiblingIndex(textIndex + 1);
        }
    }
    
    private void UpdateDisplay()
    {
        if (cardData == null)
        {
            // Hide all card elements
            if (elementText != null) elementText.gameObject.SetActive(false);
            if (roleText != null) roleText.gameObject.SetActive(false);
            if (atkText != null) atkText.gameObject.SetActive(false);
            if (descriptionText != null) descriptionText.gameObject.SetActive(false);
            if (descriptionBackgroundImage != null) descriptionBackgroundImage.gameObject.SetActive(false);
            if (cardImage != null) cardImage.gameObject.SetActive(false);
            if (cardArtImage != null) cardArtImage.gameObject.SetActive(false);
            if (elementIconImage != null) elementIconImage.gameObject.SetActive(false);
            if (commonBorderImage != null) commonBorderImage.gameObject.SetActive(false);
            if (cardBorderImage != null) cardBorderImage.gameObject.SetActive(false);
            if (cornerTopLeftImage != null) cornerTopLeftImage.gameObject.SetActive(false);
            if (cornerTopRightImage != null) cornerTopRightImage.gameObject.SetActive(false);
            if (cornerBottomLeftImage != null) cornerBottomLeftImage.gameObject.SetActive(false);
            if (cornerBottomRightImage != null) cornerBottomRightImage.gameObject.SetActive(false);
            if (backImage != null) backImage.gameObject.SetActive(false);
            if (backBorderImage != null) backBorderImage.gameObject.SetActive(false);
            if (backIconImage != null) backIconImage.gameObject.SetActive(false);
            return;
        }
        
        if (isRevealed)
        {
            // Show card front — back elements must never show on front (prefab may have them always on)
            HideCardBackElements();
            // Set card background image
            if (cardImage != null)
            {
                cardImage.gameObject.SetActive(true);
                cardImage.color = Color.white; // Reset to white/normal color
                // Optional: override the prefab's default frame/background sprite
                if (cardData.cardFrontSprite != null)
                {
                    cardImage.sprite = cardData.cardFrontSprite;
                }
            }
            
            // Show card artwork if available
            if (cardArtImage != null)
            {
                if (cardData.cardArtSprite != null)
                {
                    cardArtImage.gameObject.SetActive(true);
                    cardArtImage.sprite = cardData.cardArtSprite;
                    cardArtImage.color = Color.white;
                }
                else
                {
                    cardArtImage.gameObject.SetActive(false);
                }
            }
            
            // Show element icon if available
            if (elementIconImage != null)
            {
                if (cardData.elementIconSprite != null)
                {
                    elementIconImage.gameObject.SetActive(true);
                    elementIconImage.sprite = cardData.elementIconSprite;
                    elementIconImage.color = Color.black; // Black color for better visibility on cards
                }
                else
                {
                    elementIconImage.gameObject.SetActive(false);
                }
            }
            
            // Show common border (same for all cards; sprite set on prefab)
            if (commonBorderImage != null)
            {
                commonBorderImage.gameObject.SetActive(true);
                commonBorderImage.color = Color.white;
            }
            
            // Show element border if available (assigned manually in CardData)
            if (cardBorderImage != null)
            {
                if (cardData.elementBorderSprite != null)
                {
                    cardBorderImage.gameObject.SetActive(true);
                    cardBorderImage.sprite = cardData.elementBorderSprite;
                    cardBorderImage.color = Color.white;
                }
                else
                {
                    cardBorderImage.gameObject.SetActive(false);
                }
            }
            
            // Show corner decorations if available
            if (cornerTopLeftImage != null)
            {
                if (cardData.cornerTopLeftSprite != null)
                {
                    cornerTopLeftImage.gameObject.SetActive(true);
                    cornerTopLeftImage.sprite = cardData.cornerTopLeftSprite;
                    cornerTopLeftImage.color = Color.white;
                }
                else
                {
                    cornerTopLeftImage.gameObject.SetActive(false);
                }
            }
            
            if (cornerTopRightImage != null)
            {
                if (cardData.cornerTopRightSprite != null)
                {
                    cornerTopRightImage.gameObject.SetActive(true);
                    cornerTopRightImage.sprite = cardData.cornerTopRightSprite;
                    cornerTopRightImage.color = Color.white;
                }
                else
                {
                    cornerTopRightImage.gameObject.SetActive(false);
                }
            }
            
            if (cornerBottomLeftImage != null)
            {
                if (cardData.cornerBottomLeftSprite != null)
                {
                    cornerBottomLeftImage.gameObject.SetActive(true);
                    cornerBottomLeftImage.sprite = cardData.cornerBottomLeftSprite;
                    cornerBottomLeftImage.color = Color.white;
                }
                else
                {
                    cornerBottomLeftImage.gameObject.SetActive(false);
                }
            }
            
            if (cornerBottomRightImage != null)
            {
                if (cardData.cornerBottomRightSprite != null)
                {
                    cornerBottomRightImage.gameObject.SetActive(true);
                    cornerBottomRightImage.sprite = cardData.cornerBottomRightSprite;
                    cornerBottomRightImage.color = Color.white;
                }
                else
                {
                    cornerBottomRightImage.gameObject.SetActive(false);
                }
            }
            
            if (elementText != null)
            {
                elementText.gameObject.SetActive(true);
                elementText.text = cardData.element.ToString();
            }
            
            // Role and ATK are not displayed on cards
            if (roleText != null) roleText.gameObject.SetActive(false);
            if (atkText != null) atkText.gameObject.SetActive(false);
            
            // Card description textbox removed: never show description text or its background.
            if (descriptionText != null) descriptionText.gameObject.SetActive(false);
            if (descriptionBackgroundImage != null) descriptionBackgroundImage.gameObject.SetActive(false);
        }
        else
        {
            // Show card back — only SET B (enemy) reaches here; SET A is always revealed
            if (cardImage != null)
            {
                cardImage.gameObject.SetActive(true);
                if (backImage == null)
                    cardImage.color = new Color(0.5f, 0.5f, 0.5f, 1f);
                else
                    cardImage.color = Color.white;
            }
            // Show back elements only when card back is visible (SET B face-down)
            if (backImage != null) backImage.gameObject.SetActive(true);
            if (backIconImage != null) backIconImage.gameObject.SetActive(true);
            if (backBorderImage != null) backBorderImage.gameObject.SetActive(true);
            Transform t = transform;
            if (t.Find("BackImage") is Transform b) b.gameObject.SetActive(true);
            if (t.Find("BackIconImage") is Transform i) i.gameObject.SetActive(true);
            if (t.Find("BackBorderImage") is Transform r) r.gameObject.SetActive(true);
            
            // Hide front elements
            if (elementText != null) elementText.gameObject.SetActive(false);
            if (roleText != null) roleText.gameObject.SetActive(false);
            if (atkText != null) atkText.gameObject.SetActive(false);
            if (descriptionText != null) descriptionText.gameObject.SetActive(false);
            if (descriptionBackgroundImage != null) descriptionBackgroundImage.gameObject.SetActive(false);
            if (cardArtImage != null) cardArtImage.gameObject.SetActive(false);
            if (elementIconImage != null) elementIconImage.gameObject.SetActive(false);
            if (commonBorderImage != null) commonBorderImage.gameObject.SetActive(false);
            if (cardBorderImage != null) cardBorderImage.gameObject.SetActive(false);
            if (cornerTopLeftImage != null) cornerTopLeftImage.gameObject.SetActive(false);
            if (cornerTopRightImage != null) cornerTopRightImage.gameObject.SetActive(false);
            if (cornerBottomLeftImage != null) cornerBottomLeftImage.gameObject.SetActive(false);
            if (cornerBottomRightImage != null) cornerBottomRightImage.gameObject.SetActive(false);
        }
    }
}

