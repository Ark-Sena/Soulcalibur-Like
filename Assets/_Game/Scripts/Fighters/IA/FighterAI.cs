using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterInput), typeof(FighterCombat))]
[DefaultExecutionOrder(5)] // Lire le tick actualisé par FighterCombat avant la pose de l'Animator.
public sealed class FighterAI : MonoBehaviour
{
    public enum Etat { Neutre, Defense, Punition, Attaque, Repli }

    private const float CorpsACorps = 1.1f;
    private const float PorteeRiposte = 1.7f;
    private const float ProximiteBord = 1.2f;

    private ProfilIA profil;
    private FighterInput commandes;
    private FighterCombat combat;
    private FighterReaction reaction;
    private FighterProjection projection;
    private FighterGroundRecovery sol;
    private FighterHealth sante;
    private FighterMotor moteur;
    private FighterCombat adversaire;
    private FighterGroundRecovery solAdverse;
    private FighterGuard gardeAdverse;
    private FighterMotor moteurAdverse;
    private int calquesDecor;
    private int calqueBord;
    private int delai;
    private int attente;
    private int ticksChute;
    private int ticksGardeHaute;
    private uint attaqueObservee;
    private bool ripostePossible;

    public Etat EtatActuel { get; private set; }

    private void Awake()
    {
        commandes = GetComponent<FighterInput>();
        combat = GetComponent<FighterCombat>();
        reaction = GetComponent<FighterReaction>();
        projection = GetComponent<FighterProjection>();
        sol = GetComponent<FighterGroundRecovery>();
        sante = GetComponent<FighterHealth>();
        moteur = GetComponent<FighterMotor>();
        adversaire = combat.Adversaire.GetComponent<FighterCombat>();
        solAdverse = adversaire.GetComponent<FighterGroundRecovery>();
        gardeAdverse = adversaire.GetComponent<FighterGuard>();
        moteurAdverse = adversaire.GetComponent<FighterMotor>();
        calquesDecor = ~LayerMask.GetMask("Combattants");
        calqueBord = LayerMask.NameToLayer("LimitesArene");
    }

    private void OnEnable()
    {
        if (!GameModeSelection.ContreIA || GameModeSelection.ProfilActif == null)
        {
            enabled = false;
            return;
        }

        profil = GameModeSelection.ProfilActif;
        commandes.ActiverCommandesMannequin(true);
        delai = EnTicks(profil.DelaiReaction);
        attente = delai;
        ticksChute = 0;
        ticksGardeHaute = 0;
        attaqueObservee = adversaire.NumeroAttaque;
        ripostePossible = false;
    }

    private void OnDisable()
    {
        if (profil != null) commandes.ActiverCommandesMannequin(false);
        profil = null;
        EtatActuel = Etat.Neutre;
    }

    private static int EnTicks(float secondes) =>
        Mathf.Max(1, Mathf.CeilToInt(secondes / Time.fixedDeltaTime - 0.0001f));

    private void FixedUpdate()
    {
        if (!commandes.isActiveAndEnabled || Time.timeScale == 0f) return;
        if (!sante.EstVivant || !combat.Adversaire.EstVivant || moteur.BordFranchi || moteurAdverse.BordFranchi)
        {
            ChangerEtat(Etat.Neutre);
            return;
        }

        ticksGardeHaute = gardeAdverse.Posture == PostureGarde.Haute ? ticksGardeHaute + 1 : 0;
        if (projection.EnCours || !reaction.PeutGarder)
        {
            GererInterruption();
            return;
        }

        ticksChute = 0;
        if (combat.AttaqueEnCours)
        {
            ripostePossible = false;
            // A,A passe par un deuxième appui dans la fenêtre normale de FighterCombat.
            if (combat.AttaqueActuelle == CombatAction.Horizontal && !combat.DeuxiemeHorizontale &&
                combat.TickAttaque == 6 && Random.value < profil.ChanceEnchainement)
                commandes.DemanderAttaqueMannequin(CombatAction.Horizontal);
            return;
        }

        Vector3 axe = adversaire.transform.position - transform.position;
        axe.y = 0f;
        float distance = axe.magnitude;
        if (ReagirAuCoup(distance)) return;
        if (--attente > 0) return;
        attente = EnTicks(Random.Range(profil.IntervalleDecisionMin, profil.IntervalleDecisionMax));
        ChoisirAction(distance, axe.normalized);
    }

    private void GererInterruption()
    {
        ChangerEtat(projection.EnCours && !projection.Subie ? Etat.Attaque : Etat.Defense);
        ripostePossible = false;
        attaqueObservee = adversaire.NumeroAttaque;
        attente = delai;
        if (projection.Subie && projection.Tick == delai && Random.value < profil.ChanceDechoppe)
        {
            if (projection.EtatAnimator == EtatProjection.SubitProjectionA)
                commandes.DemanderProjectionMannequin(CombatAction.Horizontal);
            if (projection.EtatAnimator == EtatProjection.SubitProjectionB)
                commandes.DemanderProjectionMannequin(CombatAction.Vertical);
        }

        ticksChute = reaction.EnChute ? ticksChute + 1 : 0;
        if (ticksChute == delai && Random.value < profil.ChanceUkemi)
            commandes.DemanderReleveMannequin(true, PasLateral());
        if (sol.Couche) commandes.DemanderReleveMannequin(true, Vector2.zero);
    }

    private bool ReagirAuCoup(float distance)
    {
        bool percu = adversaire.AttaqueEnCours && adversaire.TickAttaque >= delai;
        bool danger = percu && adversaire.TickAttaque < adversaire.FinTickFrappe;
        // Une seule décision de garde par attaque, quel que soit le nombre de ticks actifs.
        if (percu && adversaire.NumeroAttaque != attaqueObservee)
        {
            attaqueObservee = adversaire.NumeroAttaque;
            ripostePossible = true;
            if (danger && distance < 2.5f && Random.value < profil.ChanceGarde)
            {
                bool bas = adversaire.FrappeActuelle.hauteur == AttackHeight.Low;
                ChangerEtat(Etat.Defense);
                commandes.DefinirGardeMannequin(true, bas && Random.value < profil.ChanceGardeBasse);
            }
        }

        if (reaction.BlockstunActif || (danger && commandes.Guard)) return true;
        if (EtatActuel == Etat.Defense) ChangerEtat(Etat.Neutre);
        if (danger || !ripostePossible) return false;

        ripostePossible = false;
        if (distance > PorteeRiposte || Random.value >= profil.ChancePunition) return false;
        ChangerEtat(Etat.Punition);
        if (distance < CorpsACorps && Random.value < profil.ChanceProjection)
            commandes.DemanderProjectionMannequin(CombatAction.Horizontal);
        else
            commandes.DemanderAttaqueMannequin(distance < CorpsACorps ? CombatAction.Horizontal : CombatAction.Vertical);
        return true;
    }

    private void ChoisirAction(float distance, Vector3 axe)
    {
        if (distance > profil.DistanceIdealeMax)
        {
            ChangerEtat(Etat.Neutre, Vector2.right);
            return;
        }

        if (Random.value < profil.Agressivite)
        {
            bool bord = Random.value < profil.ConscienceBord && BordOuvert(adversaire.transform.position, axe);
            ChangerEtat(Etat.Attaque);
            if (distance < CorpsACorps && !solAdverse.Couche && Random.value < profil.ChanceProjection)
            {
                bool priseA = bord || Random.value < 0.5f;
                commandes.DemanderProjectionMannequin(priseA ? CombatAction.Horizontal : CombatAction.Vertical);
            }
            else commandes.DemanderAttaqueMannequin(ChoisirCoup(distance, bord));
            return;
        }

        if (distance < profil.DistanceIdealeMin)
        {
            bool eviterBord = Random.value < profil.ConscienceBord && BordOuvert(transform.position, -axe);
            ChangerEtat(Etat.Repli, eviterBord ? PasLateral() : Vector2.left);
        }
        else ChangerEtat(Etat.Neutre, Random.value < profil.ChancePasLateral ? PasLateral() : Vector2.zero);
    }

    private CombatAction ChoisirCoup(float distance, bool bord)
    {
        if (solAdverse.Couche)
            return Random.value < profil.ChanceEnchainement ? CombatAction.VerticaleBasAvant : CombatAction.PiedBas;
        if (bord)
            return Random.value < 0.5f ? CombatAction.PiedArriere : CombatAction.VerticaleBasArriere;
        if (distance < CorpsACorps)
        {
            if (ticksGardeHaute >= delai && Random.value < profil.ChanceGardeBasse) return CombatAction.PiedBas;
            return Random.Range(0, 5) switch
            {
                0 => CombatAction.HorizontaleBasArriere,
                1 => CombatAction.PiedBas,
                2 => CombatAction.Kick,
                3 => CombatAction.PiedAvant,
                _ => CombatAction.Horizontal
            };
        }

        return Random.Range(0, 5) switch
        {
            0 => CombatAction.VerticaleBasAvant,
            1 => CombatAction.VerticaleAvant,
            2 => CombatAction.HorizontaleArriere,
            3 => CombatAction.SteelSlicer,
            _ => CombatAction.Vertical
        };
    }

    // Arrêter le rayon au premier obstacle évite de confondre un mur et une limite ouverte derrière lui.
    private bool BordOuvert(Vector3 position, Vector3 direction) =>
        Physics.Raycast(position, direction, out RaycastHit contact, ProximiteBord,
            calquesDecor, QueryTriggerInteraction.Ignore) && contact.collider.gameObject.layer == calqueBord;

    private static Vector2 PasLateral() => Random.value < 0.5f ? Vector2.up : Vector2.down;

    private void ChangerEtat(Etat etat, Vector2 direction = default)
    {
        EtatActuel = etat;
        commandes.DefinirGardeMannequin(false);
        commandes.DefinirDeplacementMannequin(direction);
    }
}
