using UnityEngine;

[RequireComponent(typeof(FighterHealth))]
public class TrainingHealthRegeneration : MonoBehaviour
{
    [SerializeField, Min(0f)] private float delaiSansDegats = 2f;
    [SerializeField, Min(1f)] private float pointsParSeconde = 25f;
    [SerializeField] private bool restaurationComplete;

    private FighterHealth sante;
    private int viePrecedente;
    private float debutRegeneration;
    private float pointsAccumules;

    private void OnEnable()
    {
        if (GameModeSelection.ModeChoisi != GameMode.Training)
        {
            enabled = false;
            return;
        }

        sante = GetComponent<FighterHealth>();
        viePrecedente = sante.PointsVie;
        debutRegeneration = Time.time + delaiSansDegats;
        pointsAccumules = 0f;
        sante.VieModifiee += ObserverVie;
    }

    private void ObserverVie()
    {
        if (sante.PointsVie < viePrecedente)
        {
            debutRegeneration = Time.time + delaiSansDegats;
            pointsAccumules = 0f;
        }
        viePrecedente = sante.PointsVie;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;
        // Attend la fin des attaques de cette image pour préserver leurs effets d'impact.
        if (!sante.EstVivant)
        {
            sante.RestaurerVie();
            pointsAccumules = 0f;
            return;
        }
        if (sante.PointsVie == sante.PointsVieMaximum || Time.time < debutRegeneration) return;

        if (restaurationComplete)
        {
            sante.RestaurerVie();
            return;
        }

        pointsAccumules += pointsParSeconde * Time.deltaTime;
        int points = Mathf.FloorToInt(pointsAccumules);
        if (points == 0) return;
        pointsAccumules -= points;
        sante.DefinirPointsVie(sante.PointsVie + points);
    }

    private void OnDisable()
    {
        if (sante != null) sante.VieModifiee -= ObserverVie;
    }
}
