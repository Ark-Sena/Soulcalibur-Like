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
