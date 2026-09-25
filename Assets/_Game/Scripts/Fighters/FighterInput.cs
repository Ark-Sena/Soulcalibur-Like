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
    private InputAction actionDeplacement;
    private bool commandesMannequin;

    public Vector2 Deplacement { get; private set; }
    public bool Guard { get; private set; }
    public event Action<CombatAction> AttaqueDemandee;

    private void Awake()
    {
        if (clavierRouge) return;
        if (actionsEntree == null)
        {
            Debug.LogError("FighterInput : renseigner les actions d’entrée.", this);
            enabled = false;
            return;
        }
        actionDeplacement = actionsEntree.FindAction("Player/Move", true).Clone();
        // Les flèches sont réservées au rouge ; WASD et la manette restent au bleu.
        for (int i = 0; i < actionDeplacement.bindings.Count; i++)
            if (actionDeplacement.bindings[i].path.StartsWith("<Keyboard>/") &&
                actionDeplacement.bindings[i].path.EndsWith("Arrow"))
                actionDeplacement.ApplyBindingOverride(i, "");
    }

    private void OnEnable() => actionDeplacement?.Enable();

    private void OnDisable()
    {
        actionDeplacement?.Disable();
        Deplacement = Vector2.zero;
        Guard = false;
    }

    private void OnDestroy() => actionDeplacement?.Dispose();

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
        Keyboard clavier = Keyboard.current;
        if (clavierRouge)
        {
            LireClavierRouge(clavier);
            return;
        }
        Deplacement = Vector2.ClampMagnitude(actionDeplacement.ReadValue<Vector2>(), 1f);
        Gamepad manette = Gamepad.current;
        Guard = manette?.buttonSouth.isPressed == true || clavier?.gKey.isPressed == true;
        if (manette?.buttonWest.wasPressedThisFrame == true || clavier?.xKey.wasPressedThisFrame == true)
            AttaqueDemandee?.Invoke(CombatAction.Horizontal);
        else if (manette?.buttonNorth.wasPressedThisFrame == true || clavier?.yKey.wasPressedThisFrame == true)
            AttaqueDemandee?.Invoke(CombatAction.Vertical);
        else if (manette?.buttonEast.wasPressedThisFrame == true || clavier?.bKey.wasPressedThisFrame == true)
            AttaqueDemandee?.Invoke(CombatAction.Kick);
    }

    private void LireClavierRouge(Keyboard clavier)
    {
        Deplacement = Vector2.zero;
        Guard = false;
        if (clavier == null) return;

        float horizontal = (clavier.rightArrowKey.isPressed ? 1f : 0f) - (clavier.leftArrowKey.isPressed ? 1f : 0f);
        float vertical = (clavier.upArrowKey.isPressed ? 1f : 0f) - (clavier.downArrowKey.isPressed ? 1f : 0f);
        Deplacement = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        Guard = clavier.numpad0Key.isPressed;

        if (clavier.numpad1Key.wasPressedThisFrame) AttaqueDemandee?.Invoke(CombatAction.Horizontal);
        else if (clavier.numpad2Key.wasPressedThisFrame) AttaqueDemandee?.Invoke(CombatAction.Vertical);
        else if (clavier.numpad3Key.wasPressedThisFrame) AttaqueDemandee?.Invoke(CombatAction.Kick);
    }
}
