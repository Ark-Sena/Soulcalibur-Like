using UnityEngine;

public class FighterGuardVisual : MonoBehaviour
{
    [SerializeField] private FighterInput commandes;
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
            bouclier.enabled = commandes != null && commandes.isActiveAndEnabled && commandes.Guard;
    }
}
