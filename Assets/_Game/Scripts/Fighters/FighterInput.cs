using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum CombatAction
{
    Horizontal,
    Vertical,
    Kick,
    // Dans l'Animator, 3 désigne le deuxième coup de A,A.
    PiedBas = 4
}

[DefaultExecutionOrder(-100)]
public class FighterInput : MonoBehaviour
{
    [SerializeField] private InputActionAsset actionsEntree;
    [SerializeField] private bool clavierRouge;
    [Tooltip("Seuil d’engagement du stick après la zone morte. Le retour au neutre se fait à la moitié de ce seuil.")]
    [SerializeField, Range(0.05f, 0.9f)] private float seuilDirection = 0.3f;
    [SerializeField, Range(0.1f, 1f)] private float seuilAccroupissement = 0.5f;
    private InputActionMap actionsCombat;
    private InputAction actionDeplacement;
    private InputAction actionHorizontal;
    private InputAction actionVertical;
    private InputAction actionKick;
    private InputAction actionGarde;
    private FighterMovement mouvement;
    private bool commandesMannequin;

    public Vector2 Deplacement { get; private set; }
    public bool Guard { get; private set; }
    public bool AccroupissementDemande { get; private set; }
    public event Action<CombatAction> AttaqueDemandee;

    private void Awake()
    {
        mouvement = GetComponent<FighterMovement>();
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

    private void OnEnable() => actionsCombat?.Enable();

    private void OnDisable()
    {
        actionsCombat?.Disable();
        Deplacement = Vector2.zero;
        Guard = false;
        AccroupissementDemande = false;
    }

    private void OnDestroy() => actionsCombat?.Dispose();

    public void ActiverCommandesMannequin(bool actives)
    {
        commandesMannequin = actives;
        Deplacement = Vector2.zero;
        Guard = false;
        AccroupissementDemande = false;
    }

    public void DefinirGardeMannequin(bool enGarde, bool accroupi = false)
    {
        if (!commandesMannequin) return;
        Guard = enGarde;
        AccroupissementDemande = enGarde && accroupi;
    }

    public void DemanderAttaqueMannequin(CombatAction action)
    {
        if (commandesMannequin && isActiveAndEnabled && Time.timeScale > 0f)
            AttaqueDemandee?.Invoke(action);
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            Deplacement = Vector2.zero;
            return;
        }
        if (commandesMannequin) return;
        Deplacement = LireDirection(actionDeplacement.ReadValue<Vector2>());
        Guard = actionGarde.IsPressed();
        // Bas + G, diagonales basses incluses, avec les bindings Move/Guard existants.
        AccroupissementDemande = Guard && Deplacement.y <= -seuilAccroupissement;
        if (actionHorizontal.WasPressedThisFrame())
            AttaqueDemandee?.Invoke(CombatAction.Horizontal);
        else if (actionVertical.WasPressedThisFrame())
            AttaqueDemandee?.Invoke(CombatAction.Vertical);
        else if (actionKick.WasPressedThisFrame())
        {
            bool basArriere = Deplacement.y < 0f && mouvement != null && mouvement.EstVersArriere(Deplacement.x);
            AttaqueDemandee?.Invoke(basArriere ? CombatAction.PiedBas : CombatAction.Kick);
        }
    }

    private Vector2 LireDirection(Vector2 entree)
    {
        float seuil = Deplacement == Vector2.zero ? seuilDirection : seuilDirection * 0.5f;
        if (entree.sqrMagnitude < seuil * seuil) return Vector2.zero;
        // Huit secteurs de 45°. Le stick et la croix donnent la même direction de combat.
        const float tangenteDemiSecteur = 0.41421356f;
        float x = Mathf.Abs(entree.x);
        float y = Mathf.Abs(entree.y);
        if (y < x * tangenteDemiSecteur) return new Vector2(Mathf.Sign(entree.x), 0f);
        if (x < y * tangenteDemiSecteur) return new Vector2(0f, Mathf.Sign(entree.y));
        return new Vector2(Mathf.Sign(entree.x), Mathf.Sign(entree.y)).normalized;
    }
}
