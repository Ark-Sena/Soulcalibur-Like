using UnityEngine;

public class FighterCombat : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterInput commandes;
    [SerializeField] private FighterHealth sante;
    [SerializeField] private FighterHealth adversaire;
    [SerializeField, Min(0f)] private float portee = 1.6f;

    [Header("Dégâts X / Y / B")]
    [SerializeField, Min(0)] private int degatsX = 10;
    [SerializeField, Min(0)] private int degatsY = 15;
    [SerializeField, Min(0)] private int degatsB = 20;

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

    private void Attaquer(int touche)
    {
        if (commandes == null || !commandes.isActiveAndEnabled || !PeutToucher()) return;
        int degats;
        switch (touche)
        {
            case 0: degats = degatsX; break;
            case 1: degats = degatsY; break;
            case 2: degats = degatsB; break;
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
