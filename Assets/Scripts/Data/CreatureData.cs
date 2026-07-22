
using UnityEngine;
 
// Asset de donnees pures. Correspond au bloc "creatureTypes" du JSON.
[CreateAssetMenu(fileName = "NewCreature", menuName = "Veilleurs/Creature")]
public class CreatureData : ScriptableObject
{
    [Header("Identite")]
    public string id;                    // ex: "sentinelle"
    public string displayName;           // ex: "Sentinelle Rouillee"
 
    [Header("Combat")]
    [Tooltip("Nombre de des lances par la creature")]
    public int numDice = 2;
    [Tooltip("Faces du de (6 = d6)")]
    public int dieMax = 6;
    [Tooltip("Force d'attaque : bonus fixe ajoute au meilleur de lance")]
    public int attackPower = 1;
    [Tooltip("Points de volonte : degats encaisses avant de tomber")]
    public int willpower = 6;
 
    [Header("Deplacement nocturne")]
    [Tooltip("Ordre de deplacement la nuit : les plus PETITES valeurs bougent en premier. " +
             "Deux creatures ne peuvent pas occuper la meme case : celle qui arrive sur une " +
             "case occupee saute a la suivante.")]
    public int moveOrder = 10;
 
    [Header("Recompense")]
    [Tooltip("Or gagne en la vainquant")]
    public int goldReward = 1;
 
    [TextArea]
    public string description;
}