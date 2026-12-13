using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterInput), typeof(FighterHealth), typeof(FighterImpactResolver))]
public sealed class FighterHaptics : MonoBehaviour
{
    private const int SeuilDegatsLourds = 17;
    private const float ToucheLourdeLent = 0.44f, ToucheLourdeRapide = 0.70f, ToucheLourdeDuree = 0.125f;
    private const float ToucheLegereLent = 0.20f, ToucheLegereRapide = 0.36f, ToucheLegereDuree = 0.085f;
    private const float BlocageLent = 0.13f, BlocageRapide = 0.30f, BlocageDuree = 0.075f;
    private const float ParadeLent = 0.30f, ParadeRapide = 0.64f, ParadeDuree = 0.10f;
    private const float EliminationLent = 0.65f, EliminationRapide = 0.42f, EliminationDuree = 0.20f;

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
        if (derniersDegats >= SeuilDegatsLourds) Impulsion(ToucheLourdeLent, ToucheLourdeRapide, ToucheLourdeDuree);
        else Impulsion(ToucheLegereLent, ToucheLegereRapide, ToucheLegereDuree);
        derniersDegats = 0;
    }

    private void SurBlocage() => Impulsion(BlocageLent, BlocageRapide, BlocageDuree);
    private void SurParade() => Impulsion(ParadeLent, ParadeRapide, ParadeDuree);

    private void ObserverManche()
    {
        bool combatActif = gestionnaire.CombatActif;
        if (combatActifAvant && !combatActif && (!sante.EstVivant || (sortie != null && sortie.EstSortiDuRing)))
            Impulsion(EliminationLent, EliminationRapide, EliminationDuree);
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
