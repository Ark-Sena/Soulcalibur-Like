using UnityEngine;

[DefaultExecutionOrder(100), DisallowMultipleComponent]
public sealed class LivresBibliotheque : MonoBehaviour
{
    [SerializeField] private AnimationClip secousse;
    [SerializeField, Min(1)] private int tickSecousse = 31;
    [SerializeField, Min(1)] private int finSansChute = 19;
    [SerializeField] private AnimationClip priseA;
    [SerializeField] private AnimationClip priseB;
    [SerializeField] private AnimationClip verticaleBloquee;

    private FighterCombat[] combattants;
    private FighterReaction[] reactions;
    private FighterProjection[] projections;
    private BattleManager bataille;
    private AnimationClip lecture;
    private int tick;
    private int fin;

    private void OnEnable()
    {
        combattants = FindObjectsByType<FighterCombat>();
        reactions = FindObjectsByType<FighterReaction>();
        projections = FindObjectsByType<FighterProjection>();
        bataille = FindAnyObjectByType<BattleManager>();
        foreach (FighterCombat joueur in combattants)
            joueur.GetComponent<FighterImpactResolver>().CoupBloque += SurBlocage;
    }

    private void OnDisable()
    {
        foreach (FighterCombat joueur in combattants)
            if (joueur != null && joueur.TryGetComponent(out FighterImpactResolver impacts))
                impacts.CoupBloque -= SurBlocage;
        Reposer();
    }

    private void SurBlocage()
    {
        if (bataille == null || !bataille.CombatActif || verticaleBloquee == null) return;
        foreach (FighterReaction cible in reactions)
        {
            if (cible == null || !cible.BlockstunActif || cible.ActionImpact != CombatAction.VerticaleBasAvant) continue;

            // Le contact est résolu après FixedUpdate. Le tick zéro correspond au blocage du 3B.
            Demarrer(verticaleBloquee);
            Avancer();
            return;
        }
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

        // La secousse du 6B4 est visible même à vide dans les relevés PAL.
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
