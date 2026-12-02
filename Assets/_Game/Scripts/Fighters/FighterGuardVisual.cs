using UnityEngine;

public class FighterGuardVisual : MonoBehaviour
{
    [SerializeField] private FighterGuard garde;
    [SerializeField] private Renderer bouclier;

    private void OnEnable() => ActualiserBouclier();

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
