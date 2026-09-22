using UnityEngine;
using UnityEngine.Serialization;

public class FighterCombat : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterInput commandes;
    [SerializeField] private FighterHealth sante;
    [SerializeField] private FighterHealth adversaire;
    [SerializeField, Min(0f)] private float portee = 1.6f;

    [Header("Dégâts Horizontal / Vertical / Kick")]
    [FormerlySerializedAs("degatsX")]
    [SerializeField, Min(0)] private int degatsHorizontal = 10;
    [FormerlySerializedAs("degatsY")]
    [SerializeField, Min(0)] private int degatsVertical = 15;
    [FormerlySerializedAs("degatsB")]
    [SerializeField, Min(0)] private int degatsKick = 20;

    public float Portee => portee;
    public FighterHealth Adversaire => adversaire;

    private void OnEnable()
    {
        if (commandes != null) commandes.AttaqueDemandee += Attaquer;
    }

    private void OnDisable()
    {
        if (commandes != null) commandes.AttaqueDemandee -= Attaquer;
    }

    private void Attaquer(CombatAction action)
    {
        if (commandes == null || !commandes.isActiveAndEnabled || !PeutToucher()) return;
        int degats;
        switch (action)
        {
            case CombatAction.Horizontal: degats = degatsHorizontal; break;
            case CombatAction.Vertical: degats = degatsVertical; break;
            case CombatAction.Kick: degats = degatsKick; break;
            default: return;
        }
        adversaire.RecevoirDegats(degats);
    }

    public bool PeutToucher()
    {
        if (sante == null || !sante.EstVivant || adversaire == null || !adversaire.EstVivant) return false;
        Vector3 ecart = adversaire.transform.position - transform.position;
        ecart.y = 0f;
        return ecart.sqrMagnitude <= portee * portee;
    }
}
