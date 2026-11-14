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

    public bool PeutRecevoirImpact(AttackHeight hauteur)
    {
        if (sante == null) sante = GetComponent<FighterHealth>();
        if (garde == null) garde = GetComponent<FighterGuard>();
        if (sortieRing == null) sortieRing = GetComponent<FighterRingOut>();
        return isActiveAndEnabled && sante != null && sante.EstVivant &&
            (sortieRing == null || !sortieRing.EstSortiDuRing) && (garde == null || !garde.Esquive(hauteur));
    }

    public void ResoudreImpact(Transform attaquant, CombatAction action, AttackHeight hauteur, int degats, float recul, bool autoriseEjection = false)
    {
        if (attaquant == null || !PeutRecevoirImpact(hauteur)) return;
        if (garde != null && garde.PeutBloquer(hauteur))
        {
            reaction.BloquerCoup(action);
            CoupBloque?.Invoke();
            return;
        }

        int vieAvantImpact = sante.PointsVie;
        sante.RecevoirDegats(degats);
        if (sante.PointsVie >= vieAvantImpact) return;

        reaction.RecevoirCoup(action);
        deplacement.AppliquerRecul(attaquant.position, recul, autoriseEjection);
        DegatsRecus?.Invoke();
    }
}
