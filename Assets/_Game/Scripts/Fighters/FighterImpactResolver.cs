using System;
using UnityEngine;

[RequireComponent(typeof(FighterHealth), typeof(FighterReaction), typeof(FighterMovement))]
[RequireComponent(typeof(FighterGuard))]
public class FighterImpactResolver : MonoBehaviour
{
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

    public bool PeutRecevoirImpact(AttackHeight hauteur, int degatsAuSol = 0) =>
        PeutRecevoirImpact(hauteur, degatsAuSol, out _, out _);

    private int VarianteRebond(FighterAttackProfile.Attaque coup) =>
        coup.toucheEnChute.VarianteAuTick(reaction != null ? reaction.TickDuLanceur : -1);

    private bool PeutRecevoirImpact(AttackHeight hauteur, int degatsAuSol, out PostureGarde posture, out bool accroupi)
    {
        if (sante == null) sante = GetComponent<FighterHealth>();
        if (garde == null) garde = GetComponent<FighterGuard>();
        if (sortieRing == null) sortieRing = GetComponent<FighterRingOut>();
        posture = garde != null ? garde.Posture : PostureGarde.Aucune;
        accroupi = posture == PostureGarde.Basse || (garde != null && garde.AccroupiSansGarde);
        if (reaction != null && reaction.HitstunActif && !reaction.EnChute)
            accroupi = reaction.AccroupiALImpact;
        return isActiveAndEnabled && sante != null && sante.EstVivant && (projection == null || projection.PeutRecevoirCoupDebout) &&
            (sortieRing == null || !sortieRing.EstSortiDuRing) && !(accroupi && hauteur == AttackHeight.High) &&
            (sol == null || !sol.Couche || degatsAuSol > 0);
    }

    // Renvoie vrai dès que la cible accepte le contact, même pour un coup bloqué ou sans dégâts.
    public bool ResoudreImpact(Transform attaquant, CombatAction action, FighterAttackProfile.Attaque coup, int ticksActifsEcoules = 0)
    {
        var rebond = coup.toucheEnChute;
        int variante = VarianteRebond(coup);
        if (attaquant == null || variante < 0 || !PeutRecevoirImpact(coup.hauteur, coup.degatsAuSol, out PostureGarde posture, out bool accroupi)) return false;
        if (posture == PostureGarde.Basse && ticksActifsEcoules < coup.delaiContactGardeBasse) return false;
        if (sol != null && sol.Couche)
        {
            sante.RecevoirDegats(coup.degatsAuSol);
            DegatsRecus?.Invoke();
            return true;
        }
        if (!coup.imparable && combat != null && combat.PeutDevier(coup, out FighterThrowProfile riposte))
        {
            if (riposte != null && projection != null && attaquant.TryGetComponent(out FighterProjection cible) &&
                projection.SaisirApresTouche(cible, riposte)) return true;
            // Le geste de déviation PAL dure 34 ticks avant le retour au contrôle.
            if (attaquant.TryGetComponent(out FighterReaction devie))
                devie.RecevoirCoup(CombatAction.FrappeDeviee, coup.hauteur, false, 0.68f);
            return true;
        }
        if (!coup.imparable && FighterGuard.PeutBloquer(posture, coup.hauteur))
        {
            reaction.BloquerCoup(action, coup.hauteur, accroupi, coup.blockstun, coup.riposteAnticipee);
            Vector3 poussee = Poussee(attaquant, coup.reculBlocage, coup, blocage: true);
            deplacement.AppliquerPoussee(poussee * 0.75f);
            if (attaquant.TryGetComponent(out FighterMovement mouvementAttaquant))
                mouvementAttaquant.AppliquerPoussee(poussee * -0.25f);
            CoupBloque?.Invoke();
            return true;
        }

        bool enChute = reaction.EnChute;
        if (accroupi && !enChute && coup.hitstunAccroupi > 0f)
            coup.hitstun = coup.hitstunAccroupi;
        bool toucheAerienne = enChute && rebond.degats > 0 && (!rebond.ApresLanceur || variante > 0);
        bool suiteDuCoup = !rebond.ApresLanceur && reaction.ActionImpact == rebond.chutePrealable;
        bool nouveauRebond = toucheAerienne && (suiteDuCoup || variante > 0);
        PostureAuSol? arrivee = enChute ? PostureAuSol.Dos : coup.postureApresChute;
        if (accroupi && coup.retablitAccroupi) arrivee = null;
        if (toucheAerienne)
        {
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
        int vieAvantImpact = sante.PointsVie;
        sante.RecevoirDegats(coup.degats);
        if (sante.PointsVie >= vieAvantImpact) return true;

        if (enChute && !nouveauRebond)
            reaction.ContinuerChuteApresCoup();
        else
            reaction.RecevoirCoup(action, coup, accroupi, arrivee, variante);
        deplacement.AppliquerPoussee(Poussee(attaquant, coup.reculTouche, coup), coup.peutEjecter);
        DegatsRecus?.Invoke();
        FighterThrowProfile prise = coup.priseSurTouche;
        if (!enChute && sante.EstVivant && projection != null && prise != null &&
            (!accroupi || prise.SaisitAccroupi) && attaquant.TryGetComponent(out FighterProjection saisie))
            saisie.SaisirApresTouche(projection, prise);
        return true;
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
