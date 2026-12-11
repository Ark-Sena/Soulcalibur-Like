using UnityEngine;

public enum TrainingBehavior
{
    Idle,
    Guard,
    Attack
}

[RequireComponent(typeof(FighterInput))]
[DefaultExecutionOrder(-90)]
public class TrainingDummy : MonoBehaviour
{
    [SerializeField] private TrainingBehavior comportement = TrainingBehavior.Idle;
    [SerializeField, Min(0.1f)] private float intervalleAttaque = 1.5f;
    [SerializeField] private bool gardeAccroupie;
    [SerializeField] private CombatAction attaque = CombatAction.Horizontal;

    private FighterInput commandes;
    private float tempsAvantAttaque;

    public TrainingBehavior Comportement => comportement;
    public bool GardeAccroupie => gardeAccroupie;

    public string LibelleComportement => comportement switch
    {
        TrainingBehavior.Guard => gardeAccroupie ? "Garde basse" : "Garde haute",
        TrainingBehavior.Attack => "Attaque",
        _ => "Immobile"
    };

    public void DefinirComportement(TrainingBehavior nouveauComportement, bool accroupi)
    {
        comportement = nouveauComportement;
        gardeAccroupie = nouveauComportement == TrainingBehavior.Guard && accroupi;
        tempsAvantAttaque = intervalleAttaque;
        if (commandes != null && commandes.Mannequin)
            commandes.DefinirGardeMannequin(comportement == TrainingBehavior.Guard, gardeAccroupie);
    }

    public void PasserAuComportementSuivant()
    {
        if (comportement == TrainingBehavior.Idle)
            DefinirComportement(TrainingBehavior.Guard, false);
        else if (comportement == TrainingBehavior.Guard && !gardeAccroupie)
            DefinirComportement(TrainingBehavior.Guard, true);
        else if (comportement == TrainingBehavior.Guard)
            DefinirComportement(TrainingBehavior.Attack, false);
        else
            DefinirComportement(TrainingBehavior.Idle, false);
    }

    private void Awake()
    {
        if (GameModeSelection.ComportementChoisi.HasValue)
            comportement = GameModeSelection.ComportementChoisi.Value;
    }

    private void OnEnable()
    {
        if (GameModeSelection.ModeChoisi != GameMode.Training)
        {
            enabled = false;
            return;
        }

        commandes = GetComponent<FighterInput>();
        commandes.ActiverCommandesMannequin(true);
        commandes.DefinirGardeMannequin(comportement == TrainingBehavior.Guard, gardeAccroupie);
        tempsAvantAttaque = intervalleAttaque;
    }

    private void Update()
    {
        if (!commandes.isActiveAndEnabled || Time.timeScale == 0f) return;
        commandes.DefinirGardeMannequin(comportement == TrainingBehavior.Guard, gardeAccroupie);

        if (comportement != TrainingBehavior.Attack)
        {
            tempsAvantAttaque = intervalleAttaque;
            return;
        }

        tempsAvantAttaque -= Time.deltaTime;
        if (tempsAvantAttaque <= 0f)
        {
            commandes.DemanderAttaqueMannequin(attaque);
            tempsAvantAttaque = intervalleAttaque;
        }
    }

    private void OnDisable()
    {
        if (commandes != null) commandes.ActiverCommandesMannequin(false);
    }
}
