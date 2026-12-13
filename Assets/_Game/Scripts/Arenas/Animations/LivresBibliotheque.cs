using System;
using UnityEngine;

[DefaultExecutionOrder(100), DisallowMultipleComponent]
public sealed class LivresBibliotheque : MonoBehaviour
{
    private struct AbonnementBlocage
    {
        public FighterImpactResolver impacts;
        public Action rappel;
    }

    [SerializeField] private AnimationClip secousse;
    [SerializeField, Min(1)] private int tickSecousse = 31;
    [SerializeField, Min(1)] private int finSansChute = 19;
    [SerializeField] private AnimationClip priseA;
    [SerializeField] private AnimationClip priseB;
    [SerializeField] private AnimationClip verticaleBloquee;

    private FighterCombat[] combattants = Array.Empty<FighterCombat>();
    private FighterProjection[] projections = Array.Empty<FighterProjection>();
    private AbonnementBlocage[] abonnements = Array.Empty<AbonnementBlocage>();
    private BattleManager bataille;
    private AnimationClip lecture;
    private int tick;
    private int fin;

    private void OnEnable()
    {
        combattants = FindObjectsByType<FighterCombat>();
        projections = new FighterProjection[combattants.Length];
        abonnements = new AbonnementBlocage[combattants.Length];
        bataille = FindAnyObjectByType<BattleManager>();

        for (int i = 0; i < combattants.Length; i++)
        {
            FighterCombat joueur = combattants[i];
            if (joueur == null) continue;
            projections[i] = joueur.GetComponent<FighterProjection>();
            if (!joueur.TryGetComponent(out FighterImpactResolver impacts)) continue;

            FighterReaction cible = joueur.GetComponent<FighterReaction>();
            Action rappel = () => SurBlocage(cible);
            impacts.CoupBloque += rappel;
            abonnements[i] = new AbonnementBlocage { impacts = impacts, rappel = rappel };
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < abonnements.Length; i++)
        {
            if (abonnements[i].impacts != null && abonnements[i].rappel != null)
                abonnements[i].impacts.CoupBloque -= abonnements[i].rappel;
        }
        abonnements = Array.Empty<AbonnementBlocage>();
        Reposer();
    }

    private void SurBlocage(FighterReaction cible)
    {
        if (bataille == null || !bataille.CombatActif || verticaleBloquee == null) return;
        if (cible == null || !cible.BlockstunActif || cible.ActionImpact != CombatAction.VerticaleBasAvant) return;

        // Le contact est résolu après FixedUpdate. Le tick zéro correspond au blocage du 3B.
        Demarrer(verticaleBloquee);
        Avancer();
    }

    private void FixedUpdate()
    {
        if (bataille == null || !bataille.CombatActif)
        {
            Reposer();
            return;
        }

        // Les clips suivent la prise frontale depuis sa première pose à deux.
        foreach (FighterProjection projection in projections)
        {
            if (projection == null || !projection.EnPaire) continue;
            AnimationClip prise = projection.EtatAnimator switch
            {
                EtatProjection.ProjectionA => priseA,
                EtatProjection.ProjectionB => priseB,
                _ => null
            };
            if (prise == null) continue;

            Demarrer(prise, projection.Tick);
            Avancer();
            return;
        }
        // Une déchoppe interrompt les impulsions restantes.
        if (lecture != null && (lecture == priseA || lecture == priseB)) Reposer();

        // La secousse du 6B4 se déclenche même à vide au tick de frappe.
        foreach (FighterCombat joueur in combattants)
        {
            if (secousse == null || joueur == null || !joueur.AttaqueEnCours ||
                joueur.AttaqueActuelle != CombatAction.FaintWindHole || joueur.TickAttaque != tickSecousse) continue;

            Demarrer(secousse, 1);
            // La seconde oscillation n'a été observée que si ce coup fait tomber l'adversaire.
            if (joueur.Adversaire == null || !joueur.Adversaire.TryGetComponent(out FighterReaction cible) ||
                !cible.EnChute || cible.ActionImpact != CombatAction.FaintWindHole)
                fin = finSansChute;
        }

        Avancer();
    }

    private void Demarrer(AnimationClip clip, int premierTick = 0)
    {
        lecture = clip;
        tick = premierTick;
        fin = Mathf.RoundToInt(clip.length * clip.frameRate);
    }

    private void Avancer()
    {
        if (lecture == null) return;
        if (tick >= fin)
        {
            Reposer();
            return;
        }

        lecture.SampleAnimation(gameObject, tick / lecture.frameRate);
        tick++;
    }

    private void Reposer()
    {
        if (lecture != null) lecture.SampleAnimation(gameObject, 0f);
        lecture = null;
    }
}
