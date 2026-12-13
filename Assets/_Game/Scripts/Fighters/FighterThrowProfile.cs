using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Projection")]
public sealed class FighterThrowProfile : ScriptableObject
{
    [Serializable]
    public sealed class Trajet
    {
        [SerializeField] private AnimationCurve lateral = new();
        [SerializeField] private AnimationCurve avance = new();
        [SerializeField] private AnimationCurve orientation = new();

        public Vector3 Position(float tick) => new Vector3(lateral.Evaluate(tick), 0f, avance.Evaluate(tick));
        public Quaternion Rotation(float tick) => Quaternion.Euler(0f, orientation.Evaluate(tick), 0f);
    }

    [Serializable]
    public struct Impact
    {
        [Min(0)] public int tick;
        [Min(0)] public int degats;
    }

    [Header("Ticks à 50 Hz depuis la saisie")]
    [SerializeField, Min(1)] private int finAttaquant;
    [SerializeField, Min(1)] private int finDefenseur;
    [SerializeField] private Impact[] impacts = Array.Empty<Impact>();
    [Tooltip("Tick où la victime peut franchir un bord ouvert. Zéro désactive la sortie.")]
    [SerializeField, Min(0)] private int tickEjection;
    [Header("Trajets au sol dans le repère de la prise")]
    [SerializeField] private Trajet attaquant = new();
    [SerializeField] private Trajet defenseur = new();
    [Header("Prise déclenchée par une attaque")]
    [SerializeField] private EtatProjection gesteAttaquant;
    [SerializeField] private EtatProjection gesteDefenseur;
    [SerializeField] private PostureAuSol reception;
    [SerializeField] private bool saisitAccroupi;
    [Tooltip("Écart maximal des combattants à l'impact pour passer de la frappe à la prise, en mètres.")]
    [SerializeField, Min(0f)] private float porteeSurTouche;

    public EtatProjection GesteAttaquant => gesteAttaquant;
    public EtatProjection GesteDefenseur => gesteDefenseur;
    public PostureAuSol Reception => reception;
    public bool SaisitAccroupi => saisitAccroupi;
    public float PorteeSurTouche => porteeSurTouche;
    public bool SurTouche => porteeSurTouche > 0f && gesteAttaquant != EtatProjection.Libre;
    public int FinAttaquant => finAttaquant;
    public int FinDefenseur => finDefenseur;
    public int TickEjection => tickEjection;
    public Trajet Attaquant => attaquant;
    public Trajet Defenseur => defenseur;

    public int DegatsAuTick(int tick)
    {
        foreach (Impact impact in impacts)
            if (impact.tick == tick) return impact.degats;
        return 0;
    }
}
