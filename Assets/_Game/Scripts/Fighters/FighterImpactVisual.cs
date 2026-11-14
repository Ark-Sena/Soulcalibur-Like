using UnityEngine;

public class FighterImpactVisual : MonoBehaviour
{
    [SerializeField] private Renderer corps;
    [SerializeField] private Renderer bouclier;
    [SerializeField, Min(0f)] private float dureeFlash = 0.1f;
    [SerializeField, Min(1f)] private float intensiteBlocage = 3f;

    private MaterialPropertyBlock proprietes;
    private float finFlashCorps;
    private float finFlashBouclier;
    private bool corpsAllume;
    private bool bouclierAllume;
    private FighterImpactResolver impacts;

    private void OnEnable()
    {
        impacts = GetComponent<FighterImpactResolver>();
        if (impacts == null) return;
        impacts.DegatsRecus += AfficherDegats;
        impacts.CoupBloque += AfficherBlocage;
    }

    public void AfficherDegats()
    {
        if (!isActiveAndEnabled || corps == null) return;
        AppliquerCouleur(corps, "_BaseColor", Color.white);
        finFlashCorps = Time.time + dureeFlash;
        corpsAllume = true;
    }

    public void AfficherBlocage()
    {
        if (!isActiveAndEnabled || bouclier == null) return;
        Color couleur = bouclier.sharedMaterial.GetColor("_Color");
        Color couleurIntense = couleur * intensiteBlocage;
        couleurIntense.a = couleur.a;
        AppliquerCouleur(bouclier, "_Color", couleurIntense);
        finFlashBouclier = Time.time + dureeFlash;
        bouclierAllume = true;
    }

    private void Update()
    {
        if (corpsAllume && Time.time >= finFlashCorps)
        {
            RestaurerCouleur(corps, "_BaseColor");
            corpsAllume = false;
        }
        if (bouclierAllume && Time.time >= finFlashBouclier)
        {
            RestaurerCouleur(bouclier, "_Color");
            bouclierAllume = false;
        }
    }

    private void OnDisable()
    {
        if (impacts != null)
        {
            impacts.DegatsRecus -= AfficherDegats;
            impacts.CoupBloque -= AfficherBlocage;
        }

        if (corpsAllume) RestaurerCouleur(corps, "_BaseColor");
        if (bouclierAllume) RestaurerCouleur(bouclier, "_Color");
        corpsAllume = false;
        bouclierAllume = false;
    }

    private void RestaurerCouleur(Renderer cible, string propriete)
    {
        if (cible != null) AppliquerCouleur(cible, propriete, cible.sharedMaterial.GetColor(propriete));
    }

    private void AppliquerCouleur(Renderer cible, string propriete, Color couleur)
    {
        // Modifie uniquement ce renderer, sans toucher au matériau partagé.
        if (proprietes == null) proprietes = new MaterialPropertyBlock();
        cible.GetPropertyBlock(proprietes);
        proprietes.SetColor(propriete, couleur);
        cible.SetPropertyBlock(proprietes);
    }
}
