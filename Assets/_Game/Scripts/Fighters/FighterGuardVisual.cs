using UnityEngine;

public class FighterGuardVisual : MonoBehaviour
{
    [SerializeField] private FighterInput commandes;
    [SerializeField] private Renderer bouclier;
    private FighterGuard garde;

    private void OnEnable()
    {
        garde = commandes != null ? commandes.GetComponent<FighterGuard>() : null;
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
            bouclier.enabled = garde != null && garde.GardeActive;
    }
}
