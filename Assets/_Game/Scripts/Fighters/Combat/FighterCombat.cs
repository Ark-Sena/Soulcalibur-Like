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

    [Tooltip("Fenêtre de mémorisation en secondes pour les coups sans cadence réglée dans le profil.")]
    [SerializeField, Min(0f)] private float fenetreEnchainement = 0.08f;

    private int dureeEnTicks;
    private int premierTickMemoire;
    private double finSortieAccroupie;
    private int premierTickActif;
    private int finTicksActifs;
    private bool impactEnAttente;
    private bool secondeFrappeEnAttente;
    private CombatAction actionFrappe;
    private FighterAttackProfile.Attaque frappe;
    private FighterAttackProfile.Attaque coup;
    private CombatAction actionAttaque;
    private CombatAction? attaqueMemorisee;
    private int ticksDepuisAppui;
    private FighterAttackProfile.Enchainement? suiteDemandee;
    private bool suiteAvecGarde;
    private FighterReaction reaction;
    private FighterMotor moteur;
    private FighterAttackZone zoneAttaque;
    private FighterAttackZone zoneAdverse;
    private FighterCombat combatAdverse;
    private FighterImpactResolver impactsAdverses;
    private FighterRingOut sortieRing;
    private FighterProjection projection;

    private bool PeutAttaquer => isActiveAndEnabled && profilAttaques != null && commandes != null && commandes.isActiveAndEnabled &&
        sante != null && sante.EstVivant && adversaire != null && adversaire.EstVivant &&
        (sortieRing == null || !sortieRing.EstSortiDuRing) && (projection == null || !projection.EnCours);

    private bool PeutEnchainer => !AttaqueEnCours ||
        (coup.departCoupSuivant > 0 && ticksDepuisAppui >= coup.departCoupSuivant && ticksDepuisAppui >= finTicksActifs);

    private bool FenetreEnchainementOuverte => ticksDepuisAppui >= finTicksActifs && ticksDepuisAppui >= premierTickMemoire;

    public FighterHealth Adversaire => adversaire;
    public bool AttaqueEnCours => isActiveAndEnabled && ticksDepuisAppui < dureeEnTicks;
    public bool Occupe => AttaqueEnCours || (projection != null && projection.EnCours);
    public bool PeutCommencerProjection => PeutAttaquer && PeutEnchainer && reaction.PeutAgir;
    public bool SortieAccroupie => Time.fixedTimeAsDouble < finSortieAccroupie;
    public CombatAction AttaqueActuelle => actionAttaque;
    public int TickAttaque => ticksDepuisAppui;
    public int DebutTickFrappe => premierTickActif;
    public int FinTickFrappe => finTicksActifs;
    public FighterAttackProfile.Attaque FrappeActuelle => frappe;

    public bool PeutDevier(FighterAttackProfile.Attaque entrante, out FighterThrowProfile riposte)
    {
        riposte = coup.parade.riposte;
        return AttaqueEnCours && coup.parade.Intercepte(entrante, ticksDepuisAppui);
    }

    public PostureArme Posture { get; private set; }
    public bool DeuxiemeHorizontale { get; private set; }
    // Chaque coup accepté a son numéro, même si le même bouton est répété.
    public uint NumeroAttaque { get; private set; }
    public float DureeAttaque { get; private set; }
    public bool FenetreActive => AttaqueEnCours && ticksDepuisAppui >= premierTickActif && ticksDepuisAppui < finTicksActifs;

    public float ProgressionRecuperation
    {
        get
        {
            if (projection != null && projection.EnCours) return projection.ProgressionRecuperation;
            if (PeutEnchainer) return 1f;
            int reference = coup.departCoupSuivant > 0 ? coup.departCoupSuivant : dureeEnTicks;
            return Mathf.Clamp01((float)ticksDepuisAppui / reference);
        }
    }

    private void OnEnable()
    {
        InterrompreAttaque();
        reaction = GetComponent<FighterReaction>();
        moteur = GetComponent<FighterMotor>();
        zoneAttaque = GetComponent<FighterAttackZone>();
        zoneAdverse = adversaire != null ? adversaire.GetComponent<FighterAttackZone>() : null;
        combatAdverse = adversaire != null ? adversaire.GetComponent<FighterCombat>() : null;
        impactsAdverses = adversaire != null ? adversaire.GetComponent<FighterImpactResolver>() : null;
        zoneAttaque.PoseEvaluee += TesterImpact;
        sortieRing = GetComponent<FighterRingOut>();
        projection = GetComponent<FighterProjection>();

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
        if (zoneAttaque != null) zoneAttaque.PoseEvaluee -= TesterImpact;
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
            suiteDemandee = null;
            impactEnAttente = false;
            secondeFrappeEnAttente = false;
            return;
        }

        if (commandes.Guard)
        {
            attaqueMemorisee = null;
            if (!suiteAvecGarde) suiteDemandee = null;
        }

        if (Time.timeScale == 0f) return;
        reaction.ActualiserSortieBlocage(attaqueMemorisee.HasValue, commandes.Guard);
        if (!reaction.PeutAgir) return;

        if (attaqueMemorisee.HasValue && PeutEnchainer)
        {
            CombatAction action = attaqueMemorisee.Value;
            attaqueMemorisee = null;
            LancerAttaque(action);
        }
    }

    private void FixedUpdate()
    {
        bool enCours = AttaqueEnCours;
        if (enCours) ticksDepuisAppui++;
        if (enCours && !AttaqueEnCours && (Posture == PostureArme.HalfMoonDeath || Posture == PostureArme.FullMoonDeath))
            QuitterPosture();

        if (!PeutAttaquer || (reaction != null && !reaction.PeutAgir)) return;
        if (enCours) AvancerPendantAttaque();

        if (suiteDemandee.HasValue && (!commandes.Guard || suiteAvecGarde))
            EssayerSuite();

        if (secondeFrappeEnAttente && ticksDepuisAppui >= coup.tickSecondeFrappe)
        {
            secondeFrappeEnAttente = false;
            PreparerFrappe(coup.secondeFrappe, profilAttaques.Pour(coup.secondeFrappe));
        }
    }

    private void TesterImpact()
    {
        if (!ToucheAdversaire()) return;

        // Touche a déjà lu les deux poses de ce tick. Valider les deux contacts avant
        // que le premier impact interrompe l'attaque adverse ou mette sa vie à zéro.
        bool simultane = combatAdverse != null && combatAdverse.ToucheAdversaire();
        AppliquerImpact(simultane);
        if (simultane) combatAdverse.AppliquerImpact(true);
    }

    private bool ToucheAdversaire()
    {
        if (!impactEnAttente || !PeutAttaquer || !reaction.PeutAgir) return false;
        if (ticksDepuisAppui < premierTickActif) return false;
        if (ticksDepuisAppui >= finTicksActifs)
        {
            impactEnAttente = false;
            return false;
        }

        return impactsAdverses != null && zoneAttaque.Touche(zoneAdverse, frappe.zones);
    }

    private void AppliquerImpact(bool simultane)
    {
        // Deux coups qui s'interrompent mutuellement ne peuvent pas lancer une prise.
        var donnees = frappe;
        if (simultane) donnees.priseSurTouche = null;
        impactEnAttente = false;
        if (!impactsAdverses.ResoudreImpact(transform, actionFrappe, donnees, ticksDepuisAppui - premierTickActif)
            && AttaqueEnCours)
            impactEnAttente = true;
    }

    private void AvancerPendantAttaque()
    {
        // Une entrée en posture peut pivoter vers la cible pendant son déplacement latéral.
        if (PeutSuivreCible())
        {
            // Le premier tick corrige les trois quarts de l'écart, les suivants en corrigent 30 %.
            float proportion = coup.suiviProgressif ? (ticksDepuisAppui == 1 ? 0.75f : 0.3f) : 1f;
            moteur.OrienterVers(adversaire.transform.position, coup.suiviAuDemarrage * Time.fixedDeltaTime, proportion);
        }

        float temps = ticksDepuisAppui * Time.fixedDeltaTime;
        float avant = PasDeCourbe(coup.avance, temps);
        float lateral = PasDeCourbe(coup.lateral, temps);
        if (avant != 0f || lateral != 0f)
            moteur.Deplacer(transform.forward * avant + transform.right * lateral);
    }

    private bool PeutSuivreCible()
    {
        if (coup.suiviAuDemarrage <= 0f) return false;
        bool avantImpact = ticksDepuisAppui < premierTickActif || coup.zones == GroupeFrappe.Aucun;
        bool dansLimiteTicks = coup.ticksDeSuivi == 0 || ticksDepuisAppui <= coup.ticksDeSuivi;
        return avantImpact && dansLimiteTicks;
    }

    private static float PasDeCourbe(AnimationCurve courbe, float temps) => courbe == null || courbe.length == 0
        ? 0f : courbe.Evaluate(temps) - courbe.Evaluate(temps - Time.fixedDeltaTime);

    // Un second bouton pressé au tick suivant peut encore former une combinaison (ex. A+B, A+G).
    public bool CompleterAppui(CombatAction premier, CombatAction combinaison)
    {
        if (!PeutAttaquer || commandes.Guard || !reaction.PeutAgir || !AttaqueEnCours ||
            DeuxiemeHorizontale || actionAttaque != premier || ticksDepuisAppui > 1) return false;
        return LancerAttaque(combinaison);
    }

    public void QuitterPosture() => Posture = PostureArme.Normale;

    public bool EssayerTechnique(FighterTechniqueProfile.Commande commande)
    {
        if (!PeutAttaquer || Time.timeScale == 0f) return false;

        bool avecGarde = InclutGarde(commande.touches);
        if (commandes.Guard && !avecGarde) return false;

        if (!reaction.PeutAgir)
        {
            if (commande.pendantAttaque || !reaction.PeutMemoriserRiposte) return false;
            attaqueMemorisee = commande.coup;
            return true;
        }

        if (commande.pendantAttaque || (commande.posture != PostureArme.Normale && AttaqueEnCours))
            return PlanifierSuiteTechnique(commande, avecGarde);

        if (AttaqueEnCours && !PeutEnchainer)
        {
            // Une combinaison de plusieurs boutons peut compléter un premier appui au tick suivant.
            if (ticksDepuisAppui <= 1 && EstCombinaisonBoutons(commande.touches) && !DeuxiemeHorizontale)
                return LancerAttaque(commande.coup);

            if (FenetreEnchainementOuverte) attaqueMemorisee = commande.coup;
            return FenetreEnchainementOuverte;
        }

        return LancerAttaque(commande.coup);
    }

    private bool PlanifierSuiteTechnique(FighterTechniqueProfile.Commande commande, bool avecGarde)
    {
        int depart = commande.pendantAttaque ? commande.depart : Mathf.Max(commande.depart, finTicksActifs);
        if (commande.geste == GesteCombat.Relachement) depart += ticksDepuisAppui;
        if (ticksDepuisAppui >= depart) return LancerAttaque(commande.coup);

        dureeEnTicks = Mathf.Max(dureeEnTicks, depart + 1);
        suiteAvecGarde = avecGarde;
        suiteDemandee = new FighterAttackProfile.Enchainement
        {
            deuxiemeCoup = commande.coup,
            departAuTick = depart
        };
        return true;
    }

    public void Attaquer(CombatAction action)
    {
        if (!PeutAttaquer || commandes.Guard)
        {
            attaqueMemorisee = null;
            return;
        }

        if (Time.timeScale == 0f) return;
        if (!reaction.PeutAgir)
        {
            if (reaction.PeutMemoriserRiposte) attaqueMemorisee = action;
            return;
        }

        if (AttaqueEnCours)
        {
            if (!DeuxiemeHorizontale && profilAttaques.TrouverSuite(actionAttaque, commandes.BoutonAppuye,
                ticksDepuisAppui, out FighterAttackProfile.Enchainement suite))
            {
                suiteAvecGarde = false;
                suiteDemandee = suite;
                EssayerSuite();
                return;
            }
            if (!PeutEnchainer)
            {
                if (FenetreEnchainementOuverte) attaqueMemorisee = action;
                return;
            }
        }

        LancerAttaque(action);
    }

    private void EssayerSuite()
    {
        FighterAttackProfile.Enchainement suite = suiteDemandee.Value;
        if (ticksDepuisAppui >= suite.departAuTick)
            LancerAttaque(suite.deuxiemeCoup);
    }

    private bool LancerAttaque(CombatAction action)
    {
        FighterAttackProfile.Attaque nouvelleAttaque = profilAttaques.Pour(action);
        if (nouvelleAttaque.active <= 0f) return false;

        coup = nouvelleAttaque;
        Posture = coup.postureFinale;
        suiteAvecGarde = false;
        suiteDemandee = null;
        attaqueMemorisee = null;
        ticksDepuisAppui = 0;
        DeuxiemeHorizontale = action == CombatAction.HorizontaleSuite;
        actionAttaque = DeuxiemeHorizontale ? CombatAction.Horizontal : action;
        PreparerFrappe(actionAttaque, coup);
        secondeFrappeEnAttente = coup.tickSecondeFrappe > 0;
        DureeAttaque = Mathf.Max(0f, coup.startup) + coup.active + Mathf.Max(0f, coup.recovery);
        dureeEnTicks = EnTicks(DureeAttaque);
        premierTickMemoire = coup.departCoupSuivant > 0
            ? coup.premierAppuiSuivant
            : EnTicks(DureeAttaque - fenetreEnchainement);
        finSortieAccroupie = Time.fixedTimeAsDouble + coup.retourDeboutAuTick * (double)Time.fixedDeltaTime;
        NumeroAttaque++;
        return true;
    }

    // Le profil est en secondes. Les contacts et la fin de récupération utilisent la même horloge fixe.
    private static int EnTicks(float secondes) => Mathf.CeilToInt(secondes / Time.fixedDeltaTime - 0.0001f);

    private static bool InclutGarde(TouchesCombat touches) => (touches & TouchesCombat.G) != 0;

    // Vrai si au moins deux boutons sont actifs dans le masque (plus d'un bit à 1).
    private static bool EstCombinaisonBoutons(TouchesCombat touches)
    {
        int masque = (int)touches;
        return masque != 0 && (masque & (masque - 1)) != 0;
    }

    private void PreparerFrappe(CombatAction action, FighterAttackProfile.Attaque donnees)
    {
        actionFrappe = action;
        frappe = donnees;
        float attente = Mathf.Max(0f, frappe.startup);
        float fin = attente + Mathf.Max(0f, frappe.active);
        // Convertir une seule fois les secondes en ticks. Une fenêtre courte garde au moins un test.
        premierTickActif = ticksDepuisAppui + EnTicks(attente);
        finTicksActifs = Mathf.Max(premierTickActif + 1, ticksDepuisAppui + EnTicks(fin));
        impactEnAttente = frappe.active > 0f && frappe.zones != GroupeFrappe.Aucun;
    }

    public void InterrompreAttaque()
    {
        QuitterPosture();
        suiteAvecGarde = false;
        dureeEnTicks = 0;
        finSortieAccroupie = 0d;
        impactEnAttente = false;
        secondeFrappeEnAttente = false;
        attaqueMemorisee = null;
        suiteDemandee = null;
        DeuxiemeHorizontale = false;
    }

    public FighterAttackProfile.Attaque LireAttaque(CombatAction action)
    {
        if (AttaqueEnCours && action == actionAttaque) return frappe;
        return profilAttaques != null ? profilAttaques.Pour(action) : default;
    }
}
