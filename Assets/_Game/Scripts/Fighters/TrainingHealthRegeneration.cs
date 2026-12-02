using UnityEngine;

[RequireComponent(typeof(FighterHealth))]
public class TrainingHealthRegeneration : MonoBehaviour
{
    [SerializeField, Min(0f)] private float delaiSansDegats = 2f;

    private FighterHealth sante;
    private int viePrecedente;
    private float prochainSoin;

    private void OnEnable()
    {
        if (GameModeSelection.ModeChoisi != GameMode.Training)
        {
            enabled = false;
            return;
        }

        sante = GetComponent<FighterHealth>();
        viePrecedente = sante.PointsVie;
        prochainSoin = Time.time + delaiSansDegats;
        sante.VieModifiee += ObserverVie;
    }

    private void ObserverVie()
    {
        if (sante.PointsVie < viePrecedente)
            prochainSoin = Time.time + delaiSansDegats;
        viePrecedente = sante.PointsVie;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f || sante.PointsVie == sante.PointsVieMaximum) return;
        // Laisse les effets d'impact se jouer avant de rendre ses PV au mannequin.
        if (!sante.EstVivant || Time.time >= prochainSoin)
            sante.RestaurerVie();
    }

    private void OnDisable()
    {
        if (sante != null) sante.VieModifiee -= ObserverVie;
    }
}
