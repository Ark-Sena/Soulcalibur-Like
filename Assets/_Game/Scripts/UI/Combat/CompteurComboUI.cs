using TMPro;
using UnityEngine;

// Observe la cible d'un joueur pour afficher le compteur de combo et les dégâts cumulés.
[DisallowMultipleComponent]
public sealed class CompteurComboUI : MonoBehaviour
{
    [SerializeField] private FighterHealth cibleObservee;
    [SerializeField] private TMP_Text texteCombo;
    [SerializeField, Min(0.2f)] private float dureeAffichageApresFin = 1.6f;

    private FighterImpactResolver impacts;
    private FighterReaction reaction;
    private FighterProjection projection;
    private int viePrecedente;
    private int nombreCoups;
    private int degatsCumules;
    private float finAffichage;
    private bool etaitEnCombo;

    private void Awake() => Masquer();

    private void OnEnable()
    {
        if (cibleObservee == null) return;

        impacts = cibleObservee.GetComponent<FighterImpactResolver>();
        reaction = cibleObservee.GetComponent<FighterReaction>();
        projection = cibleObservee.GetComponent<FighterProjection>();
        viePrecedente = cibleObservee.PointsVie;

        if (impacts != null) impacts.DegatsRecus += SurDegats;
        cibleObservee.VieModifiee += SurVieModifiee;
    }

    private void OnDisable()
    {
        if (impacts != null) impacts.DegatsRecus -= SurDegats;
        if (cibleObservee != null) cibleObservee.VieModifiee -= SurVieModifiee;
    }

    private void SurVieModifiee()
    {
        if (cibleObservee == null) return;
        // Une hausse de PV (reset de manche ou soin Training) remet la référence à jour.
        if (cibleObservee.PointsVie > viePrecedente)
            viePrecedente = cibleObservee.PointsVie;
    }

    private void SurDegats()
    {
        if (cibleObservee == null) return;
        int perte = Mathf.Max(0, viePrecedente - cibleObservee.PointsVie);
        viePrecedente = cibleObservee.PointsVie;
        if (perte <= 0) return;

        if (!etaitEnCombo)
        {
            nombreCoups = 0;
            degatsCumules = 0;
        }

        nombreCoups++;
        degatsCumules += perte;
        etaitEnCombo = true;
        finAffichage = Time.time + dureeAffichageApresFin;

        bool afficher = nombreCoups >= 2 || GameModeSelection.ModeChoisi == GameMode.Training;
        if (afficher && texteCombo != null)
        {
            texteCombo.enabled = true;
            string coupsTexte = nombreCoups > 1 ? $"{nombreCoups} HITS" : "1 HIT";
            texteCombo.text = $"{coupsTexte}\n<size=68%>{degatsCumules} DMG</size>";
        }
    }

    private void Update()
    {
        if (cibleObservee == null) return;

        bool comboToujoursActif = (reaction != null && (reaction.HitstunActif || reaction.EnChute)) ||
            (projection != null && projection.Subie);
        if (!comboToujoursActif)
            etaitEnCombo = false;
        else if (nombreCoups > 0)
            finAffichage = Time.time + dureeAffichageApresFin;

        if (texteCombo != null && texteCombo.enabled && Time.time >= finAffichage)
            Masquer();
    }

    private void Masquer()
    {
        nombreCoups = 0;
        degatsCumules = 0;
        etaitEnCombo = false;
        if (texteCombo != null)
        {
            texteCombo.text = string.Empty;
            texteCombo.enabled = false;
        }
    }
}
