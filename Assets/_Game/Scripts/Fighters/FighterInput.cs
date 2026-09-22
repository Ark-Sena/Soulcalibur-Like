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
    private InputAction actionDeplacement;

    public Vector2 Deplacement { get; private set; }
    public event Action<CombatAction> AttaqueDemandee;

    private void Awake()
    {
        if (actionsEntree == null)
        {
            Debug.LogError("FighterInput : renseigner les actions d’entrée.", this);
            enabled = false;
            return;
        }
        actionDeplacement = actionsEntree.FindAction("Player/Move", true).Clone();
    }

    private void OnEnable() => actionDeplacement?.Enable();

    private void OnDisable()
    {
        actionDeplacement?.Disable();
        Deplacement = Vector2.zero;
    }

    private void OnDestroy() => actionDeplacement?.Dispose();

    private void Update()
    {
        Deplacement = Vector2.ClampMagnitude(actionDeplacement.ReadValue<Vector2>(), 1f);
        Gamepad manette = Gamepad.current;
        Keyboard clavier = Keyboard.current;
        if (manette?.buttonWest.wasPressedThisFrame == true || clavier?.xKey.wasPressedThisFrame == true)
            AttaqueDemandee?.Invoke(CombatAction.Horizontal);
        else if (manette?.buttonNorth.wasPressedThisFrame == true || clavier?.yKey.wasPressedThisFrame == true)
            AttaqueDemandee?.Invoke(CombatAction.Vertical);
        else if (manette?.buttonEast.wasPressedThisFrame == true || clavier?.bKey.wasPressedThisFrame == true)
            AttaqueDemandee?.Invoke(CombatAction.Kick);
    }
}
