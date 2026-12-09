using UnityEngine;

[RequireComponent(typeof(FighterHealth), typeof(FighterImpactResolver))]
public class TrainingHealthRegeneration : MonoBehaviour
{
    [SerializeField, Min(0f)] private float delaiSansDegats = 2f;

    private FighterHealth sante;
    private FighterImpactResolver impacts;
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
        impacts = GetComponent<FighterImpactResolver>();
        viePrecedente = sante.PointsVie;
        prochainSoin = Time.time + delaiSansDegats;
        sante.VieModifiee += ObserverVie;
        // Le coup a produit ses effets. À zéro PV, soigner le mannequin avant que la prise vérifie le KO.
        impacts.DegatsRecus += SoignerSiNecessaire;
    }

    private void ObserverVie()
    {
        if (sante.PointsVie < viePrecedente)
            prochainSoin = Time.time + delaiSansDegats;
        viePrecedente = sante.PointsVie;
    }

    private void LateUpdate() => SoignerSiNecessaire();

    private void SoignerSiNecessaire()
    {
        if (Time.timeScale == 0f || sante.PointsVie == sante.PointsVieMaximum) return;
        if (!sante.EstVivant || Time.time >= prochainSoin)
            sante.RestaurerVie();
    }

    private void OnDisable()
    {
        if (sante != null) sante.VieModifiee -= ObserverVie;
        if (impacts != null) impacts.DegatsRecus -= SoignerSiNecessaire;
    }
}
