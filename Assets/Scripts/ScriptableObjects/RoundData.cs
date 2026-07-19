using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject that holds card data for a complete round.
/// Contains 5 cards for SET A and 5 cards for SET B.
/// Create round assets from this in the Unity Editor.
/// </summary>
[CreateAssetMenu(fileName = "New Round", menuName = "Card Game/Round Data")]
public class RoundData : ScriptableObject
{
    [Header("SET A Cards (Left Side - Always Visible)")]
    [Tooltip("5 cards that will always be visible on the left side.")]
    public List<CardData> setACards = new List<CardData>();
    
    [Header("SET B Cards (Right Side - Start Face Down)")]
    [Tooltip("5 cards that start face down on the right side.")]
    public List<CardData> setBCards = new List<CardData>();
    
    /// <summary>
    /// Validates that the round has exactly 5 cards in each set.
    /// </summary>
    private void OnValidate()
    {
        if (setACards == null)
            setACards = new List<CardData>();
        if (setBCards == null)
            setBCards = new List<CardData>();
            
        // Ensure exactly 5 cards per set
        while (setACards.Count < 5)
            setACards.Add(null);
        while (setACards.Count > 5)
            setACards.RemoveAt(setACards.Count - 1);
            
        while (setBCards.Count < 5)
            setBCards.Add(null);
        while (setBCards.Count > 5)
            setBCards.RemoveAt(setBCards.Count - 1);
    }
}


















