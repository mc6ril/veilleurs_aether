using UnityEngine;
 
// Correspond au bloc "items" de ton JSON.
[CreateAssetMenu(fileName = "NewItem", menuName = "Veilleurs/Item")]
public class ItemData : ScriptableObject
{
    // Ton union TS: type: 'quest_item' | 'consumable'
    public enum ItemType { QuestItem, Consumable }
 
    [Header("Identité")]
    public string id;                    // ex: "relic_coeur"
    public string displayName;           // ex: "Relique du Cœur"
    public ItemType type;
 
    [Header("Propriétés")]
    [Tooltip("Peut-on ramasser et transporter cet objet ?")]
    public bool carriable = true;
 
    // Pour les consommables uniquement (une fiole rend des Cycles, par ex.)
    [Header("Effet (consommables)")]
    public string effect;                // ex: "regen_cycles"
    public int value;                    // ex: 2
 
    [TextArea]
    public string description;
}
 