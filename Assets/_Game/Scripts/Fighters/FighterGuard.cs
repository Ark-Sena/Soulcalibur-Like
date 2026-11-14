using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterHealth), typeof(FighterReaction))]
public class FighterGuard : MonoBehaviour
{
    private FighterInput commandes;
    private FighterCombat combat;
    private FighterHealth sante;
    private FighterReaction reaction;
    private FighterRingOut sortieRing;

    public bool GardeActive
    {
        get
        {
            if (commandes == null || combat == null || sante == null || reaction == null)
                TrouverReferences();

            return isActiveAndEnabled && sante != null && sante.EstVivant &&
                (sortieRing == null || !sortieRing.EstSortiDuRing) &&
                commandes != null && commandes.isActiveAndEnabled && commandes.Guard &&
                combat != null && combat.isActiveAndEnabled && !combat.AttaqueEnCours &&
                reaction != null && reaction.PeutGarder;
        }
    }

    public bool EstAccroupi => GardeActive && commandes.AccroupissementDemande;

    private void Awake() => TrouverReferences();

    public bool Esquive(AttackHeight hauteur)
    {
        // Une garde accroupie laisse passer les High sans blocage ni blockstun.
        return hauteur == AttackHeight.High && EstAccroupi;
    }

    public bool PeutBloquer(AttackHeight hauteur)
    {
        if (!GardeActive) return false;
        return EstAccroupi
            ? hauteur == AttackHeight.Low
            : hauteur == AttackHeight.High || hauteur == AttackHeight.Mid;
    }

    private void TrouverReferences()
    {
        commandes = GetComponent<FighterInput>();
        combat = GetComponent<FighterCombat>();
        sante = GetComponent<FighterHealth>();
        reaction = GetComponent<FighterReaction>();
        sortieRing = GetComponent<FighterRingOut>();
    }
}
