using System;
using UnityEngine;

[RequireComponent(typeof(FighterHealth), typeof(FighterReaction), typeof(FighterMovement))]
[RequireComponent(typeof(FighterGuard))]
public class FighterImpactResolver : MonoBehaviour
{
    private FighterHealth sante;
    private FighterGuard garde;
    private FighterReaction reaction;
    private FighterMovement deplacement;
    private FighterRingOut sortieRing;

    public event Action DegatsRecus;
    public event Action CoupBloque;

    private void Awake()
    {
        sante = GetComponent<FighterHealth>();
        garde = GetComponent<FighterGuard>();
        reaction = GetComponent<FighterReaction>();
        deplacement = GetComponent<FighterMovement>();
        sortieRing = GetComponent<FighterRingOut>();
    }

    public bool PeutRecevoirImpact(AttackHeight hauteur) => PeutRecevoirImpact(hauteur, out _);

    private bool PeutRecevoirImpact(AttackHeight hauteur, out PostureGarde posture)
    {
        if (sante == null) sante = GetComponent<FighterHealth>();
        if (garde == null) garde = GetComponent<FighterGuard>();
        if (sortieRing == null) sortieRing = GetComponent<FighterRingOut>();
        posture = garde != null ? garde.Posture : PostureGarde.Aucune;
        return isActiveAndEnabled && sante != null && sante.EstVivant &&
            (sortieRing == null || !sortieRing.EstSortiDuRing) && !FighterGuard.Esquive(posture, hauteur);
    }

    // Renvoie vrai dès que la cible accepte le contact, même pour un coup bloqué ou sans dégâts.
    public bool ResoudreImpact(Transform attaquant, CombatAction action, FighterAttackProfile.Attaque coup)
    {
        if (attaquant == null || !PeutRecevoirImpact(coup.hauteur, out PostureGarde posture)) return false;
        bool accroupi = posture == PostureGarde.Basse;
        if (FighterGuard.PeutBloquer(posture, coup.hauteur))
        {
            reaction.BloquerCoup(action, coup.hauteur, accroupi, coup.blockstun);
            Vector3 poussee = Poussee(attaquant, coup.reculBlocage, coup, blocage: true);
            deplacement.AppliquerPoussee(poussee * 0.75f);
            if (attaquant.TryGetComponent(out FighterMovement mouvementAttaquant))
                mouvementAttaquant.AppliquerPoussee(poussee * -0.25f);
            CoupBloque?.Invoke();
            return true;
        }

        int vieAvantImpact = sante.PointsVie;
        sante.RecevoirDegats(coup.degats);
        if (sante.PointsVie >= vieAvantImpact) return true;

        reaction.RecevoirCoup(action, coup.hauteur, accroupi, coup.hitstun);
        deplacement.AppliquerPoussee(Poussee(attaquant, coup.reculTouche, coup), coup.peutEjecter);
        DegatsRecus?.Invoke();
        return true;
    }

    private Vector3 Poussee(Transform attaquant, float distance, FighterAttackProfile.Attaque coup, bool blocage = false)
    {
        Vector3 direction = coup.reculRadial ? transform.position - attaquant.position : attaquant.forward;
        direction.y = 0f;
        float angle = blocage && coup.blocageDansAxe ? 0f : coup.angleRecul;
        return Quaternion.AngleAxis(angle, Vector3.up) * direction.normalized * Mathf.Max(0f, distance);
    }
}
