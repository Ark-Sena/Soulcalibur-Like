using System;
using UnityEngine;

[RequireComponent(typeof(FighterHealth), typeof(FighterReaction), typeof(FighterMovement))]
[RequireComponent(typeof(FighterGuard))]
public class FighterImpactResolver : MonoBehaviour
{
    // Une attaque déviée immobilise l'attaquant pendant 34 ticks à 50 Hz (0,68 s).
    private const float DureeDeviation = 0.68f;
    private const float FractionReculDefenseurBlocage = 0.75f;
    private const float FractionReculAttaquantBlocage = -0.25f;

    [Header("Sorties d'arène")]
    [Tooltip("Recul minimal en mètres pour qu'un coup debout sans chute puisse faire franchir un bord ouvert.")]
    [SerializeField, Min(0f)] private float seuilReculSortieDebout = 0.92f;

    private FighterHealth sante;
    private FighterGuard garde;
    private FighterCombat combat;
    private FighterReaction reaction;
    private FighterMovement deplacement;
    private FighterRingOut sortieRing;
    private FighterProjection projection;
    private FighterGroundRecovery sol;

    public event Action DegatsRecus;
    public event Action CoupBloque;

    private void Awake()
    {
        sante = GetComponent<FighterHealth>();
        garde = GetComponent<FighterGuard>();
        combat = GetComponent<FighterCombat>();
        reaction = GetComponent<FighterReaction>();
        deplacement = GetComponent<FighterMovement>();
        sortieRing = GetComponent<FighterRingOut>();
        projection = GetComponent<FighterProjection>();
        sol = GetComponent<FighterGroundRecovery>();
    }

    public bool PeutRecevoirImpact(AttackHeight hauteur) =>
        PeutRecevoirImpact(hauteur, 0, out _, out _);

    private int VarianteRebond(FighterAttackProfile.Attaque coup) =>
        coup.toucheEnChute.VarianteAuTick(reaction != null ? reaction.TickDuLanceur : -1);

    private bool PeutRecevoirImpact(AttackHeight hauteur, int degatsAuSol, out PostureGarde posture, out bool accroupi)
    {
        posture = garde != null ? garde.Posture : PostureGarde.Aucune;
        accroupi = posture == PostureGarde.Basse || (garde != null && garde.AccroupiSansGarde);
        if (reaction != null && reaction.HitstunActif && !reaction.EnChute)
            accroupi = reaction.AccroupiALImpact;

        return isActiveAndEnabled && sante != null && sante.EstVivant &&
            (projection == null || projection.PeutRecevoirCoupDebout) &&
            (sortieRing == null || !sortieRing.EstSortiDuRing) &&
            !(accroupi && hauteur == AttackHeight.High) &&
            (sol == null || !sol.Couche || degatsAuSol > 0);
    }

    // Renvoie vrai dès que la cible accepte le contact, même pour un coup bloqué ou sans dégâts.
    public bool ResoudreImpact(Transform attaquant, CombatAction action, FighterAttackProfile.Attaque coup, int ticksActifsEcoules = 0)
    {
        int variante = VarianteRebond(coup);
        if (attaquant == null || variante < 0 ||
            !PeutRecevoirImpact(coup.hauteur, coup.degatsAuSol, out PostureGarde posture, out bool accroupi))
            return false;

        if (posture == PostureGarde.Basse && ticksActifsEcoules < coup.delaiContactGardeBasse)
            return false;

        if (sol != null && sol.Couche)
        {
            sante.RecevoirDegats(coup.degatsAuSol);
            DegatsRecus?.Invoke();
            return true;
        }

        if (EssayerDeviation(attaquant, coup)) return true;
        if (EssayerBlocage(attaquant, action, coup, posture, accroupi)) return true;

        AppliquerTouche(attaquant, action, coup, accroupi, variante);
        return true;
    }

    private bool EssayerDeviation(Transform attaquant, FighterAttackProfile.Attaque coup)
    {
        if (coup.imparable || combat == null || !combat.PeutDevier(coup, out FighterThrowProfile riposte))
            return false;

        if (riposte != null && projection != null &&
            attaquant.TryGetComponent(out FighterProjection cible) &&
            projection.SaisirApresTouche(cible, riposte))
            return true;

        if (attaquant.TryGetComponent(out FighterReaction devie))
            devie.RecevoirCoup(CombatAction.FrappeDeviee, coup.hauteur, false, DureeDeviation);
        return true;
    }

    private bool EssayerBlocage(Transform attaquant, CombatAction action, FighterAttackProfile.Attaque coup,
        PostureGarde posture, bool accroupi)
    {
        if (coup.imparable || !FighterGuard.PeutBloquer(posture, coup.hauteur))
            return false;

        reaction.BloquerCoup(action, coup.hauteur, accroupi, coup.blockstun, coup.riposteAnticipee);
        Vector3 poussee = Poussee(attaquant, coup.reculBlocage, coup, blocage: true);
        deplacement.AppliquerPoussee(poussee * FractionReculDefenseurBlocage);
        if (attaquant.TryGetComponent(out FighterMovement mouvementAttaquant))
            mouvementAttaquant.AppliquerPoussee(poussee * FractionReculAttaquantBlocage);

        CoupBloque?.Invoke();
        return true;
    }

    private void AppliquerTouche(Transform attaquant, CombatAction action, FighterAttackProfile.Attaque coup,
        bool accroupi, int variante)
    {
        bool enChute = reaction.EnChute;
        AppliquerModificateursImpact(ref coup, accroupi, enChute, variante, out PostureAuSol? arrivee, out bool nouveauRebond);

        int vieAvantImpact = sante.PointsVie;
        sante.RecevoirDegats(coup.degats);
        // Sans perte de PV (coup neutre à 0 dégât), ne déclenche ni réaction ni prise sur touche.
        if (sante.PointsVie >= vieAvantImpact) return;

        if (enChute && !nouveauRebond)
            reaction.ContinuerChuteApresCoup();
        else
            reaction.RecevoirCoup(action, coup, accroupi, arrivee, variante);

        Vector3 poussee = Poussee(attaquant, coup.reculTouche, coup);
        bool ejection = coup.peutEjecter && !enChute &&
            deplacement.EssayerEjection(attaquant.forward, coup.ejection);
        if (!ejection && (coup.faitChuter || enChute || poussee.magnitude >= seuilReculSortieDebout))
            ejection = deplacement.EssayerEjectionParRecul(poussee);
        if (!ejection)
            deplacement.AppliquerPoussee(poussee);
        DegatsRecus?.Invoke();
        EssayerPriseSurTouche(attaquant, coup.priseSurTouche, enChute, accroupi);
    }

    private void AppliquerModificateursImpact(ref FighterAttackProfile.Attaque coup, bool accroupi,
        bool enChute, int variante, out PostureAuSol? arrivee, out bool nouveauRebond)
    {
        if (accroupi && !enChute && coup.hitstunAccroupi > 0f)
            coup.hitstun = coup.hitstunAccroupi;

        var rebond = coup.toucheEnChute;
        bool toucheAerienne = enChute && rebond.degats > 0 && (!rebond.ApresLanceur || variante > 0);
        bool suiteDuCoup = !rebond.ApresLanceur && reaction.ActionImpact == rebond.chutePrealable;
        nouveauRebond = toucheAerienne && (suiteDuCoup || variante > 0);

        arrivee = enChute ? PostureAuSol.Dos : coup.postureApresChute;
        if (accroupi && coup.retablitAccroupi) arrivee = null;
        if (!toucheAerienne) return;

        coup.degats = rebond.degats;
        coup.hitstun = rebond.hitstun;
        coup.reculTouche = rebond.recul;
        coup.angleRecul = rebond.angle;
        if (rebond.retombeSurLeVentre) arrivee = PostureAuSol.Ventre;

        if (variante > 0)
        {
            var relance = rebond.relances[variante - 1];
            coup.hitstun = relance.clip.length;
            arrivee = relance.PostureFinale;
        }
    }

    private void EssayerPriseSurTouche(Transform attaquant, FighterThrowProfile prise, bool enChute, bool accroupi)
    {
        if (enChute || !sante.EstVivant || projection == null || prise == null) return;
        if (accroupi && !prise.SaisitAccroupi) return;

        if (attaquant.TryGetComponent(out FighterProjection saisie))
            saisie.SaisirApresTouche(projection, prise);
    }

    public void RecevoirDegatsProjection(int degats)
    {
        if (!sante.EstVivant || degats <= 0) return;
        sante.RecevoirDegats(degats);
        DegatsRecus?.Invoke();
    }

    private Vector3 Poussee(Transform attaquant, float distance, FighterAttackProfile.Attaque coup, bool blocage = false)
    {
        Vector3 direction = coup.reculRadial ? transform.position - attaquant.position : attaquant.forward;
        direction.y = 0f;
        float angle = blocage && coup.angleBlocageSpecifique ? coup.angleBlocage : coup.angleRecul;
        return Quaternion.AngleAxis(angle, Vector3.up) * direction.normalized * Mathf.Max(0f, distance);
    }
}
