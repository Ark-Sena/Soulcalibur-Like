using System;
using UnityEngine;

public enum DirectionUkemi { Arriere, Avant, Gauche, Droite }

[CreateAssetMenu(menuName = "Combat/Récupération rapide")]
public sealed class FighterUkemiProfile : ScriptableObject
{
    [Serializable]
    public class Mouvement : FighterGroundRecovery.Trajet
    {
        [Tooltip("Premier tick de l’animation où le joueur peut agir.")]
        [Min(1)] public int reprise = 20;
    }

    [Header("Ticks à 50 Hz depuis l’impact")]
    [SerializeField, Min(0)] private int premierAppui = 3;
    [SerializeField, Min(0)] private int premierDepart = 28;
    [SerializeField, Min(0)] private int dernierAppui = 43;
    [Header("Les quatre états consécutifs du calque Sol")]
    [SerializeField, Min(1)] private int premierEtatAnimator = 15;
    [SerializeField] private Mouvement arriere, avant, gauche, droite;

    public int PremierDepart => premierDepart;
    public int DernierAppui => dernierAppui;
    public bool Accepte(int tick) => tick >= premierAppui && tick <= dernierAppui;
    public int EtatAnimator(DirectionUkemi sens) => premierEtatAnimator + (int)sens;

    public Mouvement Pour(DirectionUkemi sens) => sens switch
    {
        DirectionUkemi.Avant => avant,
        DirectionUkemi.Gauche => gauche,
        DirectionUkemi.Droite => droite,
        _ => arriere
    };
}
