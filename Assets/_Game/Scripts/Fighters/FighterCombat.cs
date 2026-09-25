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

    [Header("Délai après attaque (secondes)")]
    [SerializeField, Min(0f)] private float delaiHorizontal = 0.35f;
    [SerializeField, Min(0f)] private float delaiVertical = 0.50f;
    [SerializeField, Min(0f)] private float delaiKick = 0.30f;

    [Header("Distance de recul")]
    [SerializeField, Min(0f)] private float reculHorizontal = 0.2f;
    [SerializeField, Min(0f)] private float reculVertical = 0.5f;
    [SerializeField, Min(0f)] private float reculKick = 0.35f;

    private float prochaineAttaqueAutorisee;

    public float Portee => portee;
    public FighterHealth Adversaire => adversaire;

    private void OnEnable()
    {
        prochaineAttaqueAutorisee = 0f;

        if (commandes != null)
            commandes.AttaqueDemandee += Attaquer;
    }

    private void OnDisable()
    {
        if (commandes != null)
            commandes.AttaqueDemandee -= Attaquer;
    }

    private void Attaquer(CombatAction action)
    {
        if (commandes == null ||
            !commandes.isActiveAndEnabled ||
            Time.time < prochaineAttaqueAutorisee)
        {
            return;
        }

        if (commandes.Guard)
            return;

        if (sante == null ||
            !sante.EstVivant ||
            adversaire == null ||
            !adversaire.EstVivant)
        {
            return;
        }

        int degats;
        float delai;
        float recul;

        switch (action)
        {
            case CombatAction.Horizontal:
                degats = degatsHorizontal;
                delai = delaiHorizontal;
                recul = reculHorizontal;
                break;

            case CombatAction.Vertical:
                degats = degatsVertical;
                delai = delaiVertical;
                recul = reculVertical;
                break;

            case CombatAction.Kick:
                degats = degatsKick;
                delai = delaiKick;
                recul = reculKick;
                break;

            default:
                return;
        }

        // Une attaque bloque les suivantes, même si elle ne touche pas.
        prochaineAttaqueAutorisee = Time.time + delai;

        if (!PeutToucher())
            return;

        FighterInput commandesAdversaire =
            adversaire.GetComponent<FighterInput>();

        FighterImpactVisual effetImpact =
            adversaire.GetComponent<FighterImpactVisual>();

        // La garde bloque les dégâts et le recul.
        if (commandesAdversaire != null && commandesAdversaire.Guard)
        {
            effetImpact?.AfficherBlocage();
            return;
        }

        int vieAvantImpact = adversaire.PointsVie;

        adversaire.RecevoirDegats(degats);

        if (adversaire.PointsVie < vieAvantImpact)
        {
            effetImpact?.AfficherDegats();

            Vector3 direction =
                adversaire.transform.position - transform.position;

            direction.y = 0f;

            adversaire.transform.position +=
                direction.normalized * recul;
        }
    }

    public bool PeutToucher()
    {
        if (sante == null ||
            !sante.EstVivant ||
            adversaire == null ||
            !adversaire.EstVivant)
        {
            return false;
        }

        Vector3 ecart =
            adversaire.transform.position - transform.position;

        ecart.y = 0f;

        return ecart.sqrMagnitude <= portee * portee;
    }
}