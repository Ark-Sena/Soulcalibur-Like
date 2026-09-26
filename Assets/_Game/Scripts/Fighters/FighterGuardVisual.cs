using UnityEngine;

public class FighterGuardVisual : MonoBehaviour
{
    [SerializeField] private FighterInput commandes;
    [SerializeField] private Renderer bouclier;
    private FighterCombat combat;

    private void OnEnable()
    {
        combat = commandes != null ? commandes.GetComponent<FighterCombat>() : null;
        ActualiserBouclier();
    }
    private void LateUpdate() => ActualiserBouclier();

    private void OnDisable()
    {
        if (bouclier != null) bouclier.enabled = false;
    }

    private void ActualiserBouclier()
    {
        if (bouclier != null)
            bouclier.enabled = combat != null
                ? combat.GardeActive
                : commandes != null && commandes.isActiveAndEnabled && commandes.Guard;
    }
}
