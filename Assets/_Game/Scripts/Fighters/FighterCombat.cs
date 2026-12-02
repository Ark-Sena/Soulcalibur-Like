using UnityEngine;

[RequireComponent(typeof(FighterReaction), typeof(FighterImpactResolver), typeof(FighterAttackZone))]
[RequireComponent(typeof(FighterMotor))]
public class FighterCombat : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterInput commandes;
    [SerializeField] private FighterHealth sante;
    [SerializeField] private FighterHealth adversaire;
    [SerializeField] private FighterAttackProfile profilAttaques;

    [Tooltip("Temps avant la fin de la récupération pendant lequel le prochain appui est mémorisé (secondes).")]
    [SerializeField, Min(0f)] private float fenetreEnchainement = 0.08f;

    private float prochaineAttaqueAutorisee;
    private float debutAttaque;
    private float debutActive;
    private float finActive;
    private bool impactEnAttente;
    private FighterAttackProfile.Attaque coup;
    private CombatAction actionAttaque;
    private CombatAction? attaqueMemorisee;
    private int ticksDepuisAppui;
    private bool suiteDemandee;
    private FighterReaction reaction;
    private FighterMotor moteur;
    private FighterAttackZone zoneAttaque;
    private FighterRingOut sortieRing;

    private bool PeutAttaquer => isActiveAndEnabled && profilAttaques != null && commandes != null && commandes.isActiveAndEnabled &&
        sante != null && sante.EstVivant && adversaire != null && adversaire.EstVivant &&
        (sortieRing == null || !sortieRing.EstSortiDuRing);

    private bool FenetreEnchainementOuverte => Time.time >= finActive &&
        Time.time >= prochaineAttaqueAutorisee - fenetreEnchainement;

    public FighterHealth Adversaire => adversaire;
    public bool AttaqueEnCours => isActiveAndEnabled && Time.time < prochaineAttaqueAutorisee;
    public CombatAction AttaqueActuelle => actionAttaque;
    public bool DeuxiemeHorizontale { get; private set; }
    // Chaque coup accepté a son numéro, même si le même bouton est répété.
    public uint NumeroAttaque { get; private set; }
    public float DureeAttaque => prochaineAttaqueAutorisee - debutAttaque;
    public bool FenetreActive => AttaqueEnCours && Time.time >= debutActive && Time.time < finActive;
    public float ProgressionRecuperation => AttaqueEnCours
        ? Mathf.Clamp01((Time.time - debutAttaque) / (prochaineAttaqueAutorisee - debutAttaque))
        : 1f;

    private void OnEnable()
    {
        InterrompreAttaque();
        reaction = GetComponent<FighterReaction>();
        moteur = GetComponent<FighterMotor>();
        zoneAttaque = GetComponent<FighterAttackZone>();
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
            suiteDemandee = false;
            impactEnAttente = false;
            return;
        }

        if (commandes.Guard)
        {
            attaqueMemorisee = null;
            suiteDemandee = false;
        }
        if (Time.timeScale == 0f) return;
        if (reaction != null && !reaction.PeutAgir) return;

        if (attaqueMemorisee.HasValue && !AttaqueEnCours)
        {
            CombatAction action = attaqueMemorisee.Value;
            attaqueMemorisee = null;
            Attaquer(action);
        }
    }

    private void FixedUpdate()
    {
        if (!PeutAttaquer || (reaction != null && !reaction.PeutAgir)) return;
        if (AttaqueEnCours)
        {
            ticksDepuisAppui++;
            AvancerPendantAttaque();
        }

        if (suiteDemandee && !commandes.Guard) EssayerDeuxiemeHorizontale();
        if (!impactEnAttente) return;

        float temps = Time.fixedTime;
        if (temps < debutActive && !Mathf.Approximately(temps, debutActive)) return;

        // Une fenêtre plus courte qu'un tick est testée au premier tick qui la traverse.
        if (temps >= finActive && temps - Time.fixedDeltaTime >= debutActive)
        {
            impactEnAttente = false;
            return;
        }

        FighterImpactResolver cible = CibleDansZone(coup);
        if (cible == null) return;

        // Consomme l'impact avant les événements de touche ou de blocage.
        // Une cible qui esquive peut encore se relever pendant la fenêtre active.
        impactEnAttente = false;
        if (!cible.ResoudreImpact(transform, actionAttaque, coup))
            impactEnAttente = true;
    }

    private void AvancerPendantAttaque()
    {
        if (coup.avance == null || coup.avance.length == 0) return;
        float temps = ticksDepuisAppui * Time.fixedDeltaTime;
        float distance = coup.avance.Evaluate(temps) - coup.avance.Evaluate(temps - Time.fixedDeltaTime);
        if (distance != 0f) moteur.Deplacer(transform.forward * distance);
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
            if (action == CombatAction.Horizontal && actionAttaque == CombatAction.Horizontal &&
                !DeuxiemeHorizontale && profilAttaques.AccepteDeuxiemeAppui(ticksDepuisAppui))
            {
                suiteDemandee = true;
                EssayerDeuxiemeHorizontale();
                return;
            }
            // Un appui en fin de récupération part dès la prochaine action autorisée.
            if (FenetreEnchainementOuverte) attaqueMemorisee = action;
            return;
        }

        LancerAttaque(action);
    }

    private void EssayerDeuxiemeHorizontale()
    {
        if (ticksDepuisAppui >= profilAttaques.DepartAA)
            LancerAttaque(CombatAction.Horizontal, deuxiemeHorizontale: true);
    }

    private void LancerAttaque(CombatAction action, bool deuxiemeHorizontale = false)
    {
        suiteDemandee = false;
        attaqueMemorisee = null;
        ticksDepuisAppui = 0;
        DeuxiemeHorizontale = deuxiemeHorizontale;
        coup = deuxiemeHorizontale ? profilAttaques.DeuxiemeHorizontale : profilAttaques.Pour(action);
        actionAttaque = action;
        // Le dernier appui autorisé peut arriver dans Update, après le tick de départ de la suite.
        debutAttaque = deuxiemeHorizontale ? Time.fixedTime : Time.time;
        debutActive = debutAttaque + Mathf.Max(0f, coup.startup);
        finActive = debutActive + Mathf.Max(0f, coup.active);
        prochaineAttaqueAutorisee = finActive + Mathf.Max(0f, coup.recovery);
        impactEnAttente = coup.active > 0f;
        NumeroAttaque++;
    }

    private void InterrompreAttaque()
    {
        prochaineAttaqueAutorisee = 0f;
        impactEnAttente = false;
        attaqueMemorisee = null;
        suiteDemandee = false;
        DeuxiemeHorizontale = false;
    }

    public bool PeutToucher(CombatAction action)
    {
        FighterAttackProfile.Attaque attaque = LireAttaque(action);
        FighterImpactResolver cible = CibleDansZone(attaque);
        return cible != null && cible.PeutRecevoirImpact(attaque.hauteur);
    }

    private FighterImpactResolver CibleDansZone(FighterAttackProfile.Attaque attaque)
    {
        if (sante == null || !sante.EstVivant || adversaire == null) return null;

        // Les gizmos interrogent aussi la géométrie hors du Play Mode.
        if (zoneAttaque == null) zoneAttaque = GetComponent<FighterAttackZone>();
        if (zoneAttaque == null || !zoneAttaque.Contient(adversaire.transform.position, PorteeContreAdversaire(attaque), attaque.ouverture)) return null;
        return adversaire.GetComponent<FighterImpactResolver>();
    }

    public float PorteeContreAdversaire(FighterAttackProfile.Attaque attaque)
    {
        if (attaque.allongeSurGarde > 0f && adversaire != null && adversaire.TryGetComponent(out FighterGuard garde) &&
            FighterGuard.PeutBloquer(garde.Posture, attaque.hauteur))
            return attaque.portee + attaque.allongeSurGarde;
        return attaque.portee;
    }

    public FighterAttackProfile.Attaque LireAttaque(CombatAction action)
    {
        if (AttaqueEnCours && action == actionAttaque) return coup;
        return profilAttaques != null ? profilAttaques.Pour(action) : default;
    }
}
