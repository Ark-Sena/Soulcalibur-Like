using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterInput), typeof(FighterHealth), typeof(FighterImpactResolver))]
public sealed class FighterHaptics : MonoBehaviour
{
    [SerializeField] private BattleManager gestionnaire;

    private FighterInput entree;
    private FighterHealth sante;
    private FighterImpactResolver impacts;
    private FighterReaction reaction;
    private FighterProjection projection;
    private FighterRingOut sortie;
    private Gamepad manetteActive;
    private double finImpulsion;
    private int viePrecedente;
    private int derniersDegats;
    private uint dernierImpact;
    private EtatProjection dernierEtatProjection;
    private bool combatActifAvant;

    private void Awake()
    {
        entree = GetComponent<FighterInput>();
        sante = GetComponent<FighterHealth>();
        impacts = GetComponent<FighterImpactResolver>();
        reaction = GetComponent<FighterReaction>();
        projection = GetComponent<FighterProjection>();
        sortie = GetComponent<FighterRingOut>();
    }

    private void OnEnable()
    {
        viePrecedente = sante.PointsVie;
        derniersDegats = 0;
        if (reaction != null) dernierImpact = reaction.NumeroImpact;
        if (projection != null) dernierEtatProjection = projection.EtatAnimator;
        if (gestionnaire != null)
        {
            combatActifAvant = gestionnaire.CombatActif;
            gestionnaire.EtatModifie += ObserverManche;
        }
        sante.VieModifiee += ObserverVie;
        impacts.DegatsRecus += SurTouche;
        impacts.CoupBloque += SurBlocage;
        ParametresJeu.VibrationsModifiees += ObserverOptions;
        SceneManager.activeSceneChanged += SurChangementScene;
    }

    private void OnDisable()
    {
        if (gestionnaire != null) gestionnaire.EtatModifie -= ObserverManche;
        sante.VieModifiee -= ObserverVie;
        impacts.DegatsRecus -= SurTouche;
        impacts.CoupBloque -= SurBlocage;
        ParametresJeu.VibrationsModifiees -= ObserverOptions;
        SceneManager.activeSceneChanged -= SurChangementScene;
        Arreter();
    }

    private void LateUpdate()
    {
        if (manetteActive != null && (Time.timeScale <= 0f || TransitionScene.EnCours ||
            Time.unscaledTimeAsDouble >= finImpulsion || entree.ManetteAssignee != manetteActive || !manetteActive.added))
            Arreter();

        if (reaction != null && reaction.NumeroImpact != dernierImpact)
        {
            dernierImpact = reaction.NumeroImpact;
            if (reaction.ActionImpact == CombatAction.FrappeDeviee) SurParade();
        }

        if (projection != null && projection.EtatAnimator != dernierEtatProjection)
        {
            dernierEtatProjection = projection.EtatAnimator;
            if (dernierEtatProjection == EtatProjection.RiposteFalsePurification) SurParade();
        }
    }

    private void ObserverVie()
    {
        int vie = sante.PointsVie;
        if (vie < viePrecedente) derniersDegats = viePrecedente - vie;
        viePrecedente = vie;
    }

    private void SurTouche()
    {
        if (derniersDegats >= 17) Impulsion(0.44f, 0.70f, 0.125f);
        else Impulsion(0.20f, 0.36f, 0.085f);
        derniersDegats = 0;
    }

    private void SurBlocage() => Impulsion(0.13f, 0.30f, 0.075f);
    private void SurParade() => Impulsion(0.30f, 0.64f, 0.10f);

    private void ObserverManche()
    {
        bool combatActif = gestionnaire.CombatActif;
        if (combatActifAvant && !combatActif && (!sante.EstVivant || (sortie != null && sortie.EstSortiDuRing)))
            Impulsion(0.65f, 0.42f, 0.20f);
        combatActifAvant = combatActif;
    }

    private void Impulsion(float lent, float rapide, float duree)
    {
        Gamepad manette = entree.ManetteAssignee;
        if (!ParametresJeu.Vibrations || Time.timeScale <= 0f || TransitionScene.EnCours ||
            manette == null || !manette.added) return;

        if (manetteActive != manette) Arreter();
        manetteActive = manette;
        finImpulsion = Time.unscaledTimeAsDouble + duree;
        manette.SetMotorSpeeds(lent, rapide);
    }

    private void Arreter()
    {
        if (manetteActive == null) return;
        if (manetteActive.added) manetteActive.SetMotorSpeeds(0f, 0f);
        manetteActive = null;
    }

    private void ObserverOptions()
    {
        if (!ParametresJeu.Vibrations) Arreter();
    }

    private void SurChangementScene(Scene ancienne, Scene nouvelle) => Arreter();
    private void OnApplicationQuit() => Arreter();
    private void OnDestroy() => Arreter();
}
