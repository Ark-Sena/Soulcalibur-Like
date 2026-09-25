using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum CombatAction
{
    Horizontal,
    Vertical,
    Kick
}

[DefaultExecutionOrder(-100)]
public class FighterInput : MonoBehaviour
{
    [SerializeField] private InputActionAsset actionsEntree;
    [SerializeField] private bool clavierRouge;
    private InputActionMap actionsCombat;
    private InputAction actionDeplacement;
    private InputAction actionHorizontal;
    private InputAction actionVertical;
    private InputAction actionKick;
    private InputAction actionGarde;
    private bool commandesMannequin;

    public Vector2 Deplacement { get; private set; }
    public bool Guard { get; private set; }
    public event Action<CombatAction> AttaqueDemandee;

    private void Awake()
    {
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
    }

    private void OnDestroy() => actionsCombat?.Dispose();

    public void ActiverCommandesMannequin(bool actives)
    {
        commandesMannequin = actives;
        Deplacement = Vector2.zero;
        Guard = false;
    }

    public void DefinirGardeMannequin(bool enGarde)
    {
        if (commandesMannequin) Guard = enGarde;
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
        Deplacement = Vector2.ClampMagnitude(actionDeplacement.ReadValue<Vector2>(), 1f);
        Guard = actionGarde.IsPressed();
        if (actionHorizontal.WasPressedThisFrame())
            AttaqueDemandee?.Invoke(CombatAction.Horizontal);
        else if (actionVertical.WasPressedThisFrame())
            AttaqueDemandee?.Invoke(CombatAction.Vertical);
        else if (actionKick.WasPressedThisFrame())
            AttaqueDemandee?.Invoke(CombatAction.Kick);
    }
}
