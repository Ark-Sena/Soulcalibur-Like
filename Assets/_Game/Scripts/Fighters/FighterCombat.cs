using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(FighterReaction), typeof(FighterImpactResolver), typeof(FighterAttackZone))]
[RequireComponent(typeof(FighterGuard))]
public class FighterCombat : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterInput commandes;
    [SerializeField] private FighterHealth sante;
    [SerializeField] private FighterHealth adversaire;
    [SerializeField, Min(0f)] private float portee = 1.6f;

    [Header("Hauteurs provisoires (indépendantes de Horizontal / Vertical / Kick)")]
    [Tooltip("Configuration de prototype pour tester High / Mid / Low, pas une movelist SCII vérifiée.")]
    [SerializeField] private AttackHeight hauteurHorizontal = AttackHeight.High;
    [SerializeField] private AttackHeight hauteurVertical = AttackHeight.Mid;
    [SerializeField] private AttackHeight hauteurKick = AttackHeight.Low;

    [Header("Éjection provisoire : uniquement les coups choisis explicitement")]
    [Tooltip("Autorise le ring out sur un impact non bloqué qui pousse la cible hors du ring. Désactivé en attendant une movelist vérifiée.")]
    [SerializeField] private bool horizontalPeutEjecter;
    [SerializeField] private bool verticalPeutEjecter;
    [SerializeField] private bool kickPeutEjecter;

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
    private CombatAction actionAttaque;
    private AttackHeight hauteurAttaque;
    private bool ejectionAttaque;
    private CombatAction? attaqueMemorisee;
    private FighterReaction reaction;
    private FighterAttackZone zoneAttaque;
    private FighterGuard garde;
    private FighterRingOut sortieRing;

    private bool PeutAttaquer => isActiveAndEnabled && commandes != null && commandes.isActiveAndEnabled &&
        sante != null && sante.EstVivant && adversaire != null && adversaire.EstVivant &&
        (sortieRing == null || !sortieRing.EstSortiDuRing);

    public float Portee => portee;
    public FighterHealth Adversaire => adversaire;
    public bool AttaqueEnCours => isActiveAndEnabled && Time.time < prochaineAttaqueAutorisee;
    public CombatAction AttaqueActuelle => actionAttaque;
    public AttackHeight HauteurAttaqueActuelle => hauteurAttaque;
    public bool FenetreActive => AttaqueEnCours && Time.time >= debutActive && Time.time < finActive;
    public bool GardeActive
    {
        get
        {
            if (garde == null) garde = GetComponent<FighterGuard>();
            return garde != null && garde.GardeActive;
        }
    }
    public float ProgressionRecuperation => AttaqueEnCours
        ? Mathf.Clamp01((Time.time - debutAttaque) / (prochaineAttaqueAutorisee - debutAttaque))
        : 1f;

    private void OnEnable()
    {
        InterrompreAttaque();
        reaction = GetComponent<FighterReaction>();
        zoneAttaque = GetComponent<FighterAttackZone>();
        garde = GetComponent<FighterGuard>();
        sortieRing = GetComponent<FighterRingOut>();
        if (sortieRing != null) sortieRing.SortieDuRing += InterrompreAttaque;
        if (reaction != null)
        {
            reaction.Reinitialiser();
            reaction.CoupRecu += InterrompreAttaque;
        }

        if (commandes != null)
            commandes.AttaqueDemandee += Attaquer;
    }

    private void OnDisable()
    {
        InterrompreAttaque();
        if (sortieRing != null) sortieRing.SortieDuRing -= InterrompreAttaque;
        if (reaction != null)
        {
            reaction.CoupRecu -= InterrompreAttaque;
            // BattleManager désactive déjà le combat entre les rounds.
            reaction.Reinitialiser();
        }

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
        if (reaction != null && !reaction.PeutAgir) return;

        if (!AttaqueEnCours && attaqueMemorisee.HasValue)
        {
            CombatAction action = attaqueMemorisee.Value;
            attaqueMemorisee = null;
            Attaquer(action);
        }

        if (!impactEnAttente)
            return;

        if (Time.time >= finActive)
        {
            impactEnAttente = false;
            return;
        }

        if (Time.time < debutActive || !PeutToucher())
            return;

        // Un blocage consomme aussi l'unique impact de cette attaque.
        impactEnAttente = false;
        FighterImpactResolver cible = adversaire.GetComponent<FighterImpactResolver>();
        cible?.ResoudreImpact(transform, actionAttaque, hauteurAttaque, degatsAttaque, reculAttaque, ejectionAttaque);
    }

    private void Attaquer(CombatAction action)
    {
        if (!PeutAttaquer || commandes.Guard || (reaction != null && !reaction.PeutAgir))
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
        actionAttaque = action;
        hauteurAttaque = Hauteur(action);
        ejectionAttaque = PeutEjecter(action);
        impactEnAttente = true;
    }

    private void InterrompreAttaque()
    {
        prochaineAttaqueAutorisee = 0f;
        impactEnAttente = false;
        attaqueMemorisee = null;
    }

    public bool PeutToucher()
    {
        return PeutToucher(AttaqueEnCours ? actionAttaque : CombatAction.Horizontal);
    }

    public bool PeutToucher(CombatAction action)
    {
        if (sante == null ||
            !sante.EstVivant ||
            adversaire == null ||
            !adversaire.EstVivant)
        {
            return false;
        }

        // Les gizmos interrogent aussi la géométrie hors du Play Mode.
        if (zoneAttaque == null) zoneAttaque = GetComponent<FighterAttackZone>();
        if (zoneAttaque == null || !zoneAttaque.Contient(action, adversaire.transform.position, portee)) return false;
        FighterImpactResolver cible = adversaire.GetComponent<FighterImpactResolver>();
        AttackHeight hauteur = AttaqueEnCours && action == actionAttaque ? hauteurAttaque : Hauteur(action);
        // Une esquive ne consomme pas l'impact : la cible peut se relever pendant Active.
        return cible != null && cible.PeutRecevoirImpact(hauteur);
    }

    public AttackHeight Hauteur(CombatAction action)
    {
        switch (action)
        {
            case CombatAction.Horizontal: return hauteurHorizontal;
            case CombatAction.Vertical: return hauteurVertical;
            case CombatAction.Kick: return hauteurKick;
            default: return AttackHeight.Mid;
        }
    }

    public bool PeutEjecter(CombatAction action)
    {
        switch (action)
        {
            case CombatAction.Horizontal: return horizontalPeutEjecter;
            case CombatAction.Vertical: return verticalPeutEjecter;
            case CombatAction.Kick: return kickPeutEjecter;
            default: return false;
        }
    }
}
