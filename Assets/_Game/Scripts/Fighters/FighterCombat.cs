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

    [Header("Horizontal : Startup / Active / Recovery (secondes)")]
    [SerializeField, Min(0f)] private float startupHorizontal = 0.10f;
    [SerializeField, Min(0f)] private float activeHorizontal = 0.08f;
    [SerializeField, Min(0f)] private float recoveryHorizontal = 0.17f;

    [Header("Vertical : Startup / Active / Recovery (secondes)")]
    [SerializeField, Min(0f)] private float startupVertical = 0.18f;
    [SerializeField, Min(0f)] private float activeVertical = 0.10f;
    [SerializeField, Min(0f)] private float recoveryVertical = 0.22f;

    [Header("Kick : Startup / Active / Recovery (secondes)")]
    [SerializeField, Min(0f)] private float startupKick = 0.07f;
    [SerializeField, Min(0f)] private float activeKick = 0.07f;
    [SerializeField, Min(0f)] private float recoveryKick = 0.16f;

    [Header("Distance de recul")]
    [SerializeField, Min(0f)] private float reculHorizontal = 0.2f;
    [SerializeField, Min(0f)] private float reculVertical = 0.5f;
    [SerializeField, Min(0f)] private float reculKick = 0.35f;

    private float prochaineAttaqueAutorisee;
    private float debutAttaque;
    private float debutActive;
    private float finActive;
    private bool impactEnAttente;
    private int degatsAttaque;
    private float reculAttaque;
    private CombatAction? attaqueMemorisee;

    private bool PeutAttaquer => isActiveAndEnabled && commandes != null && commandes.isActiveAndEnabled &&
        sante != null && sante.EstVivant && adversaire != null && adversaire.EstVivant;

    public float Portee => portee;
    public FighterHealth Adversaire => adversaire;
    public bool AttaqueEnCours => isActiveAndEnabled && Time.time < prochaineAttaqueAutorisee;
    public bool GardeActive => commandes != null && commandes.isActiveAndEnabled && commandes.Guard && !AttaqueEnCours;
    public float ProgressionRecuperation => AttaqueEnCours
        ? Mathf.Clamp01((Time.time - debutAttaque) / (prochaineAttaqueAutorisee - debutAttaque))
        : 1f;

    private void OnEnable()
    {
        prochaineAttaqueAutorisee = 0f;
        impactEnAttente = false;
        attaqueMemorisee = null;

        if (commandes != null)
            commandes.AttaqueDemandee += Attaquer;
    }

    private void OnDisable()
    {
        impactEnAttente = false;
        attaqueMemorisee = null;

        if (commandes != null)
            commandes.AttaqueDemandee -= Attaquer;
    }

    private void Update()
    {
        if (!PeutAttaquer)
        {
            attaqueMemorisee = null;
            impactEnAttente = false;
            return;
        }

        if (commandes.Guard) attaqueMemorisee = null;
        if (Time.timeScale == 0f) return;

        if (!AttaqueEnCours && attaqueMemorisee.HasValue)
        {
            CombatAction action = attaqueMemorisee.Value;
            attaqueMemorisee = null;
            Attaquer(action);
        }

        if (!impactEnAttente)
            return;

        // Une attaque interrompue ne doit pas reprendre au round suivant.
        if (commandes == null || !commandes.isActiveAndEnabled ||
            sante == null || !sante.EstVivant ||
            adversaire == null || !adversaire.EstVivant ||
            Time.time >= finActive)
        {
            impactEnAttente = false;
            return;
        }

        if (Time.timeScale == 0f || Time.time < debutActive || !PeutToucher())
            return;

        // Un blocage consomme aussi l'unique impact de cette attaque.
        impactEnAttente = false;
        AppliquerImpact(degatsAttaque, reculAttaque);
    }

    private void Attaquer(CombatAction action)
    {
        if (!PeutAttaquer || commandes.Guard)
        {
            attaqueMemorisee = null;
            return;
        }

        if (Time.timeScale == 0f) return;
        if (action != CombatAction.Horizontal && action != CombatAction.Vertical && action != CombatAction.Kick) return;

        if (AttaqueEnCours)
        {
            attaqueMemorisee = action;
            return;
        }

        attaqueMemorisee = null;
        int degats;
        float startup;
        float active;
        float recovery;
        float recul;

        switch (action)
        {
            case CombatAction.Horizontal:
                degats = degatsHorizontal;
                startup = startupHorizontal;
                active = activeHorizontal;
                recovery = recoveryHorizontal;
                recul = reculHorizontal;
                break;

            case CombatAction.Vertical:
                degats = degatsVertical;
                startup = startupVertical;
                active = activeVertical;
                recovery = recoveryVertical;
                recul = reculVertical;
                break;

            case CombatAction.Kick:
                degats = degatsKick;
                startup = startupKick;
                active = activeKick;
                recovery = recoveryKick;
                recul = reculKick;
                break;

            default:
                return;
        }

        debutAttaque = Time.time;
        debutActive = Time.time + Mathf.Max(0f, startup);
        finActive = debutActive + Mathf.Max(0f, active);
        // Startup, Active et Recovery bloquent les nouvelles attaques, même à vide.
        prochaineAttaqueAutorisee = finActive + Mathf.Max(0f, recovery);
        degatsAttaque = degats;
        reculAttaque = recul;
        impactEnAttente = true;
    }

    private void AppliquerImpact(int degats, float recul)
    {
        FighterInput commandesAdversaire =
            adversaire.GetComponent<FighterInput>();

        FighterImpactVisual effetImpact =
            adversaire.GetComponent<FighterImpactVisual>();

        // La garde bloque les dégâts et le recul.
        FighterCombat combatAdversaire = adversaire.GetComponent<FighterCombat>();
        bool gardeActive = combatAdversaire != null
            ? combatAdversaire.GardeActive
            : commandesAdversaire != null && commandesAdversaire.isActiveAndEnabled && commandesAdversaire.Guard;
        if (gardeActive)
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

        // Même portée horizontale, limitée au demi-disque devant le combattant.
        return ecart.sqrMagnitude <= portee * portee &&
            Vector3.Dot(transform.forward, ecart) > 0f;
    }
}
