using UnityEngine;

public enum PostureGarde
{
    Aucune,
    Haute,
    Basse
}

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterHealth), typeof(FighterReaction))]
public class FighterGuard : MonoBehaviour
{
    private FighterInput commandes;
    private FighterCombat combat;
    private FighterHealth sante;
    private FighterReaction reaction;
    private FighterMovement mouvement;
    private FighterRingOut sortieRing;

    public bool AccroupiSansGarde => commandes != null && commandes.AccroupiSansGarde &&
        combat != null && !combat.Occupe && reaction != null && reaction.PeutAgir;

    public bool GardeActive
    {
        get
        {
            if (commandes == null || combat == null || sante == null || reaction == null)
                TrouverReferences();

            return isActiveAndEnabled && sante != null && sante.EstVivant &&
                (sortieRing == null || !sortieRing.EstSortiDuRing) &&
                commandes != null && commandes.isActiveAndEnabled && commandes.Guard &&
                combat != null && combat.isActiveAndEnabled && !combat.Occupe &&
                reaction != null && reaction.PeutGarder && (mouvement == null || mouvement.PasAccepteGarde);
        }
    }

    public PostureGarde Posture
    {
        get
        {
            if (!GardeActive) return PostureGarde.Aucune;
            return commandes.AccroupissementDemande ? PostureGarde.Basse : PostureGarde.Haute;
        }
    }

    private void Awake() => TrouverReferences();

    // Règles High/Mid/Low : garde haute bloque High et Mid, garde basse bloque Low, Special est bloqué par les deux.
    public static bool PeutBloquer(PostureGarde posture, AttackHeight hauteur)
    {
        if (hauteur == AttackHeight.Special) return posture != PostureGarde.Aucune;
        if (posture == PostureGarde.Basse) return hauteur == AttackHeight.Low;
        return posture == PostureGarde.Haute && (hauteur == AttackHeight.High || hauteur == AttackHeight.Mid);
    }

    private void TrouverReferences()
    {
        commandes = GetComponent<FighterInput>();
        combat = GetComponent<FighterCombat>();
        sante = GetComponent<FighterHealth>();
        reaction = GetComponent<FighterReaction>();
        mouvement = GetComponent<FighterMovement>();
        sortieRing = GetComponent<FighterRingOut>();
    }
}
