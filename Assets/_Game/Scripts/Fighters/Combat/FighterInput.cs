using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class FighterInput : MonoBehaviour
{
    private enum PostureAttaque { Debout, Accroupi, Releve }

    // tan(22,5°) : découpe le stick en huit secteurs réguliers de 45°.
    private const float TangenteDemiSecteur = 0.4142f;

    [SerializeField] private InputActionAsset actionsEntree;
    [SerializeField] private FighterTechniqueProfile techniques;
    [SerializeField] private bool clavierRouge;
    [Tooltip("Seuil d’engagement du stick après la zone morte. Le retour au neutre se fait à la moitié de ce seuil.")]
    [SerializeField, Range(0.05f, 0.9f)] private float seuilDirection = 0.3f;
    [SerializeField, Range(0.1f, 1f)] private float seuilAccroupissement = 0.5f;
    [Tooltip("Nombre de ticks à 50 Hz pour attaquer en se relevant après avoir relâché bas.")]
    [SerializeField, Min(0)] private int ticksDeReleve = 7;

    private static readonly Gamepad[] manettes = new Gamepad[2];
    private readonly FighterCommandHistory historique = new();
    private InputActionMap actionsCombat;
    private InputAction actionDeplacement;
    private InputAction actionHorizontal;
    private InputAction actionVertical;
    private InputAction actionKick;
    private InputAction actionGarde;
    private FighterMovement mouvement;
    private FighterGuard garde;
    private FighterCombat combat;
    private FighterProjection projection;
    private FighterGroundRecovery sol;
    private FighterReaction reaction;
    private bool commandesMannequin;
    private bool accroupi;
    private double finReleve;
    private CombatAction derniereAttaqueSimple;
    private PostureAttaque posturePremierBouton;

    public Vector2 Deplacement { get; private set; }
    public bool Guard { get; private set; }
    public bool Mannequin => commandesMannequin;
    public bool AccroupissementDemande { get; private set; }
    public bool AccroupiSansGarde => accroupi && !Guard;
    public CombatAction BoutonAppuye { get; private set; }
    public Gamepad ManetteAssignee { get; private set; }
    public event Action<CombatAction> AttaqueDemandee;

    // Lecture pour l'historique Practice, indépendante de la reconnaissance des techniques.
    public TouchesCombat LireBoutonsAppuyes()
    {
        if (!isActiveAndEnabled || commandesMannequin || actionsCombat == null || Time.timeScale == 0f)
            return TouchesCombat.Aucune;

        return ConstruireMasqueTouches(actionHorizontal.WasPressedThisFrame(), actionVertical.WasPressedThisFrame(),
            actionKick.WasPressedThisFrame(), actionGarde.WasPressedThisFrame());
    }

    private bool VersArriere => mouvement != null && mouvement.EstVersArriere(Deplacement.x);

    private void Awake()
    {
        mouvement = GetComponent<FighterMovement>();
        garde = GetComponent<FighterGuard>();
        combat = GetComponent<FighterCombat>();
        projection = GetComponent<FighterProjection>();
        sol = GetComponent<FighterGroundRecovery>();
        reaction = GetComponent<FighterReaction>();

        if (actionsEntree == null)
        {
            Debug.LogError("FighterInput : renseigner les actions d’entrée.", this);
            enabled = false;
            return;
        }

        // Une copie par combattant permet de désactiver ses commandes indépendamment.
        actionsCombat = actionsEntree.FindActionMap(clavierRouge ? "PlayerRed" : "Player", true).Clone();
        actionDeplacement = actionsCombat.FindAction("Move", true);
        actionHorizontal = actionsCombat.FindAction("Horizontal", true);
        actionVertical = actionsCombat.FindAction("Vertical", true);
        actionKick = actionsCombat.FindAction("Kick", true);
        actionGarde = actionsCombat.FindAction("Guard", true);
    }

    private void OnEnable() => ActiverPeripheriques(!commandesMannequin);

    private void ActiverPeripheriques(bool actives)
    {
        if (actionsCombat == null) return;
        InputSystem.onDeviceChange -= SurPeripheriqueChange;
        if (!actives)
        {
            actionsCombat.Disable();
            ManetteAssignee = null;
            return;
        }
        AttribuerPeripheriques();
        InputSystem.onDeviceChange += SurPeripheriqueChange;
        actionsCombat.Enable();
    }

    private void SurPeripheriqueChange(InputDevice appareil, InputDeviceChange changement)
    {
        if (appareil is not (Gamepad or Keyboard)) return;
        if (changement is InputDeviceChange.Added or InputDeviceChange.Removed or
            InputDeviceChange.Reconnected or InputDeviceChange.Disconnected)
            AttribuerPeripheriques();
    }

    private void AttribuerPeripheriques()
    {
        // Débrancher la manette du bleu laisse le rouge sur sa propre manette.
        foreach (Gamepad manette in Gamepad.all)
        {
            if (Array.IndexOf(manettes, manette) >= 0) continue;
            int place = Array.FindIndex(manettes, m => m == null || !m.added);
            if (place >= 0) manettes[place] = manette;
        }

        var peripheriques = new List<InputDevice>();
        Gamepad assignee = manettes[clavierRouge ? 1 : 0];
        ManetteAssignee = assignee != null && assignee.added ? assignee : null;
        if (ManetteAssignee != null) peripheriques.Add(ManetteAssignee);
        foreach (InputDevice appareil in InputSystem.devices)
            if (appareil is Keyboard) peripheriques.Add(appareil);
        actionsCombat.devices = peripheriques.ToArray();
    }

    private void OnDisable()
    {
        InputSystem.onDeviceChange -= SurPeripheriqueChange;
        actionsCombat?.Disable();
        ReinitialiserCommandes();
    }

    private void OnDestroy() => actionsCombat?.Dispose();

    public void ActiverCommandesMannequin(bool actives)
    {
        commandesMannequin = actives;
        ReinitialiserCommandes();
        if (isActiveAndEnabled) ActiverPeripheriques(!actives);
    }

    private void ReinitialiserCommandes()
    {
        historique.Reinitialiser();
        Deplacement = Vector2.zero;
        Guard = false;
        AccroupissementDemande = false;
        accroupi = false;
        finReleve = 0d;
    }

    public void DefinirGardeMannequin(bool enGarde, bool accroupi = false)
    {
        if (!commandesMannequin) return;
        Guard = enGarde;
        AccroupissementDemande = enGarde && accroupi;
    }

    private bool PeutCommanderMannequin => commandesMannequin && isActiveAndEnabled && Time.timeScale > 0f;

    // Dans le repère du mannequin, +X désigne toujours l'avance, même après un changement de côté.
    private Vector2 DirectionMannequin(Vector2 direction)
    {
        if (mouvement != null && mouvement.EstVersArriere(1f)) direction = -direction;
        return LireDirection(direction);
    }

    public void DefinirDeplacementMannequin(Vector2 direction)
    {
        if (PeutCommanderMannequin) Deplacement = DirectionMannequin(direction);
    }

    public void DemanderAttaqueMannequin(CombatAction action)
    {
        if (!PeutCommanderMannequin) return;
        BoutonAppuye = action;
        TransmettreAttaque(action);
    }

    public void DemanderProjectionMannequin(CombatAction bouton)
    {
        if (!PeutCommanderMannequin || projection == null) return;
        if (bouton != CombatAction.Horizontal && bouton != CombatAction.Vertical) return;
        DefinirGardeMannequin(!projection.Subie);
        DemanderAttaqueMannequin(bouton);
        DefinirGardeMannequin(false);
    }

    public void DemanderReleveMannequin(bool garde, Vector2 direction)
    {
        if (!PeutCommanderMannequin) return;
        Vector2 entree = DirectionMannequin(direction);
        if (garde) reaction?.DemanderUkemi(entree);
        sol?.MemoriserEntree(garde, entree);
    }

    private void Update()
    {
        if (commandesMannequin) return;
        if (Time.timeScale == 0f)
        {
            Deplacement = Vector2.zero;
            return;
        }
        Deplacement = LireDirection(actionDeplacement.ReadValue<Vector2>());
        Guard = actionGarde.IsPressed();
        bool appuiGarde = actionGarde.WasPressedThisFrame();

        if (appuiGarde) reaction?.DemanderUkemi(Deplacement);
        sol?.MemoriserEntree(Guard || appuiGarde, Deplacement);
        ActualiserPostureAccroupie();

        bool horizontal = actionHorizontal.WasPressedThisFrame();
        bool vertical = actionVertical.WasPressedThisFrame();
        bool pied = actionKick.WasPressedThisFrame();

        if (techniques != null && LireTechnique(horizontal, vertical, pied, appuiGarde)) return;
        if (EssayerDeuxBoutons(horizontal, vertical, pied)) return;

        if (horizontal)
            DemanderAttaque(CombatAction.Horizontal, CombatAction.HorizontaleAccroupie, CombatAction.HorizontaleRelevee);
        else if (vertical)
            DemanderAttaque(CombatAction.Vertical, CombatAction.VerticaleAccroupie, CombatAction.VerticaleRelevee);
        else if (pied)
            DemanderAttaque(CombatAction.Kick, CombatAction.PiedAccroupi, CombatAction.PiedReleve);
    }

    private void ActualiserPostureAccroupie()
    {
        bool bas = Deplacement.y <= -seuilAccroupissement;
        AccroupissementDemande = Guard && bas;

        if (Guard)
        {
            accroupi = AccroupissementDemande && garde != null && garde.GardeActive;
            finReleve = 0d;
        }
        else if (accroupi && EstAttaqueQuiReleve())
        {
            // Ces attaques sortent de la position accroupie, même si le stick reste en bas.
            accroupi = false;
        }
        else if (accroupi && !bas)
        {
            accroupi = false;
            finReleve = Time.fixedTimeAsDouble + ticksDeReleve * (double)Time.fixedDeltaTime;
        }
    }

    private bool EstAttaqueQuiReleve() => combat != null && combat.AttaqueEnCours &&
        combat.AttaqueActuelle is CombatAction.TimeHole or CombatAction.ShinVanish or CombatAction.WingBlade;

    private bool LireTechnique(bool horizontal, bool vertical, bool pied, bool appuiGarde)
    {
        int tick = (int)Math.Round(Time.fixedTimeAsDouble / Time.fixedDeltaTime);
        TouchesCombat appuis = ConstruireMasqueTouches(horizontal, vertical, pied, appuiGarde);
        TouchesCombat tenues = ConstruireMasqueTouches(
            actionHorizontal.IsPressed(), actionVertical.IsPressed(), actionKick.IsPressed(), Guard);

        historique.Observer(LireDirectionPaveNumerique(), tenues, tick);
        if (combat == null || (sol != null && sol.Actif) || (projection != null && projection.EnCours))
            return false;

        bool debout = LirePostureAttaque() == PostureAttaque.Debout;
        if (techniques.Essayer(historique, combat, debout, appuis, tenues, tick)) return true;
        if (appuiGarde) combat.QuitterPosture();
        return false;
    }

    // Convertit le stick en notation pavé numérique relative à l'adversaire (5 neutre, 6 avant, 4 arrière).
    private int LireDirectionPaveNumerique()
    {
        int x = Deplacement.x == 0f ? 0 : (VersArriere ? -1 : 1);
        int y = Deplacement.y == 0f ? 0 : (Deplacement.y > 0f ? 1 : -1);
        return 5 + x + 3 * y;
    }

    private static TouchesCombat ConstruireMasqueTouches(bool a, bool b, bool k, bool g) =>
        (a ? TouchesCombat.A : 0) | (b ? TouchesCombat.B : 0) |
        (k ? TouchesCombat.K : 0) | (g ? TouchesCombat.G : 0);

    // Gère les combinaisons A+B, B+K et A+K, même si le second bouton arrive au tick suivant.
    private bool EssayerDeuxBoutons(bool horizontal, bool vertical, bool pied)
    {
        int nombreAppuis = (horizontal ? 1 : 0) + (vertical ? 1 : 0) + (pied ? 1 : 0);
        if (nombreAppuis == 0) return false;
        if (Guard || (sol != null && sol.Actif) || (projection != null && projection.Subie)) return false;

        bool appuisSepares = nombreAppuis == 1;
        if (appuisSepares)
        {
            horizontal |= BoutonAppuye == CombatAction.Horizontal && actionHorizontal.IsPressed();
            vertical |= BoutonAppuye == CombatAction.Vertical && actionVertical.IsPressed();
            pied |= BoutonAppuye == CombatAction.Kick && actionKick.IsPressed();
        }

        PostureAttaque posture = appuisSepares ? posturePremierBouton : LirePostureAttaque();
        CombatAction? coup = CoupDeuxBoutons(horizontal, vertical, pied, posture);
        if (!coup.HasValue) return false;
        if (appuisSepares && (combat == null || !combat.CompleterAppui(derniereAttaqueSimple, coup.Value))) return false;

        BoutonAppuye = coup.Value;
        if (!appuisSepares) TransmettreAttaque(coup.Value);
        return true;
    }

    private PostureAttaque LirePostureAttaque()
    {
        bool sortAccroupi = combat != null && combat.SortieAccroupie;
        if (accroupi || (sortAccroupi && Deplacement.y <= -seuilAccroupissement)) return PostureAttaque.Accroupi;
        if (sortAccroupi || Time.fixedTimeAsDouble < finReleve) return PostureAttaque.Releve;
        return PostureAttaque.Debout;
    }

    private CombatAction? CoupDeuxBoutons(bool horizontal, bool vertical, bool pied, PostureAttaque posture)
    {
        if (horizontal && vertical && !pied)
        {
            if (posture == PostureAttaque.Accroupi)
                return Deplacement.y < 0f && VersArriere ? CombatAction.ShinVanish : null;
            if (posture == PostureAttaque.Releve) return CombatAction.FlagDance;
            if (Deplacement == Vector2.down) return CombatAction.ColdStitch;
            if (Deplacement == Vector2.zero) return CombatAction.SteelSlicer;
            return null;
        }

        bool unSeulBoutonArme = horizontal != vertical;
        if (posture != PostureAttaque.Debout || !pied || !unSeulBoutonArme) return null;
        if (Deplacement == Vector2.zero) return horizontal ? CombatAction.DividingThrust : CombatAction.AutumnRequiem;
        if (vertical && Deplacement.y == 0f && VersArriere) return CombatAction.StoneThrow;
        return null;
    }

    private void DemanderAttaque(CombatAction debout, CombatAction bas, CombatAction releve)
    {
        BoutonAppuye = debout;
        posturePremierBouton = LirePostureAttaque();

        CombatAction action;
        if (posturePremierBouton == PostureAttaque.Accroupi)
        {
            action = bas;
            if (debout == CombatAction.Vertical && Deplacement.y < 0f && Deplacement.x != 0f)
                action = VersArriere ? CombatAction.WingBlade : CombatAction.TimeHole;
        }
        else if (posturePremierBouton == PostureAttaque.Releve) action = releve;
        else action = CoupDebout(debout);

        derniereAttaqueSimple = action;
        TransmettreAttaque(action);
    }

    private void TransmettreAttaque(CombatAction action)
    {
        if (sol != null && sol.TraiterAttaque(BoutonAppuye, action)) return;
        if (projection != null && projection.Subie)
        {
            projection.EssayerDechoppe(BoutonAppuye);
            return;
        }
        if (Guard && !AccroupissementDemande &&
            (BoutonAppuye == CombatAction.Horizontal || BoutonAppuye == CombatAction.Vertical))
        {
            projection?.Tenter(BoutonAppuye);
            return;
        }
        AttaqueDemandee?.Invoke(action);
    }

    private CombatAction CoupDebout(CombatAction bouton) => LireDirectionPaveNumerique() switch
    {
        1 => ChoisirCoup(bouton, CombatAction.HorizontaleBasArriere, CombatAction.VerticaleBasArriere, CombatAction.PiedBas),
        2 => ChoisirCoup(bouton, CombatAction.HorizontaleBas, CombatAction.VerticaleBas, CombatAction.PiedVersBas),
        3 => ChoisirCoup(bouton, CombatAction.HorizontaleBasAvant, CombatAction.VerticaleBasAvant, CombatAction.PiedBasAvant),
        4 => ChoisirCoup(bouton, CombatAction.HorizontaleArriere, CombatAction.VerticaleArriere, CombatAction.PiedArriere),
        6 => ChoisirCoup(bouton, CombatAction.HorizontaleAvant, CombatAction.VerticaleAvant, CombatAction.PiedAvant),
        _ => bouton
    };

    private static CombatAction ChoisirCoup(CombatAction bouton, CombatAction horizontal, CombatAction vertical, CombatAction pied)
    {
        if (bouton == CombatAction.Horizontal) return horizontal;
        return bouton == CombatAction.Vertical ? vertical : pied;
    }

    private Vector2 LireDirection(Vector2 entree)
    {
        float seuil = Deplacement == Vector2.zero ? seuilDirection : seuilDirection * 0.5f;
        if (entree.sqrMagnitude < seuil * seuil) return Vector2.zero;

        // Le stick et la croix donnent la même direction de combat sur 8 secteurs.
        float x = Mathf.Abs(entree.x);
        float y = Mathf.Abs(entree.y);
        if (y < x * TangenteDemiSecteur) return new Vector2(Mathf.Sign(entree.x), 0f);
        if (x < y * TangenteDemiSecteur) return new Vector2(0f, Mathf.Sign(entree.y));
        return new Vector2(Mathf.Sign(entree.x), Mathf.Sign(entree.y)).normalized;
    }
}
