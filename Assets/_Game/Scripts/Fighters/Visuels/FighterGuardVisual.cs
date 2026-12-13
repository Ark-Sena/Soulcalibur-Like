using UnityEngine;

public class FighterGuardVisual : MonoBehaviour
{
    [SerializeField] private FighterGuard garde;
    [SerializeField] private Renderer bouclier;
    [SerializeField, Min(1f)] private float intensiteBlocage = 4.2f;
    [SerializeField, Min(0.05f)] private float dureeMaintienApresBlocage = 0.28f;

    private FighterImpactResolver impacts;
    private MaterialPropertyBlock proprietes;
    private float finOndeBlocage = -100f;

    private void Awake()
    {
        impacts = GetComponentInParent<FighterImpactResolver>();
        proprietes = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (impacts != null)
            impacts.CoupBloque += AfficherBlocage;
        ActualiserBouclier();
    }

    private void LateUpdate() => ActualiserBouclier();

    private void AfficherBlocage()
    {
        if (!isActiveAndEnabled || bouclier == null) return;
        // Le shader anime l'onde à partir de l'instant du dernier blocage.
        finOndeBlocage = Time.time + dureeMaintienApresBlocage;
        bouclier.GetPropertyBlock(proprietes);
        proprietes.SetFloat("_DebutOnde", Time.time);
        proprietes.SetFloat("_IntensiteOnde", intensiteBlocage);
        bouclier.SetPropertyBlock(proprietes);
    }

    private void OnDisable()
    {
        if (impacts != null)
            impacts.CoupBloque -= AfficherBlocage;
        finOndeBlocage = -100f;
        if (bouclier != null)
        {
            bouclier.SetPropertyBlock(null);
            bouclier.enabled = false;
        }
    }

    private void ActualiserBouclier()
    {
        if (bouclier != null)
            bouclier.enabled = (garde != null && garde.GardeActive) || Time.time <= finOndeBlocage;
    }
}
