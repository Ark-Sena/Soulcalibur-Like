using System.Collections.Generic;
using UnityEngine;

// Applique la variante de couleur choisie sur les matériaux d'armure/tissu rouge sans toucher au prefab.
[DisallowMultipleComponent]
public sealed class FighterPaletteVisual : MonoBehaviour
{
    private static readonly int PropCouleurVariante = Shader.PropertyToID("_CouleurVarianteArmure");
    private static readonly int PropLuminositeVariante = Shader.PropertyToID("_LuminositeVariante");

    private static readonly string[] PrefixesArmure =
    {
        "Mitsurugi_RedArmour01",
        "Mitsurugi_RedArmourTrim",
        "Mitsurugi_RedLacing",
        "Mitsurugi_DarkTrousers",
        "Mitsurugi_ChestLacing",
        "Mitsurugi_RedFabric",
        "Mitsurugi_ArmourLacing",
        "Mitsurugi_ArmourAtlas"
    };

    [SerializeField] private bool estJoueur2;
    [SerializeField] private SkinnedMeshRenderer surface;

    private readonly List<Material> materiauxClones = new();

    private void Awake()
    {
        if (surface == null)
            surface = GetComponentInChildren<SkinnedMeshRenderer>();
    }

    private void Start()
    {
        VarianteArmure variante = estJoueur2
            ? GameModeSelection.VarianteJoueur2
            : GameModeSelection.VarianteJoueur1;
        AppliquerVariante(variante);
    }

    public void AppliquerVariante(VarianteArmure variante)
    {
        if (surface == null) return;
        if (variante == VarianteArmure.RougeOriginal) return;

        LireReglagesVariante(variante, out Color couleur, out float luminosite);
        Material[] materiaux = surface.sharedMaterials;
        bool modifie = false;

        for (int i = 0; i < materiaux.Length; i++)
        {
            Material original = materiaux[i];
            if (original == null || !EstMateriauArmure(original.name)) continue;

            Material copie = new Material(original);
            copie.SetColor(PropCouleurVariante, couleur);
            copie.SetFloat(PropLuminositeVariante, luminosite);
            materiaux[i] = copie;
            materiauxClones.Add(copie);
            modifie = true;
        }

        if (modifie)
            surface.sharedMaterials = materiaux;
    }

    private void OnDestroy()
    {
        foreach (Material copie in materiauxClones)
        {
            if (copie != null) Destroy(copie);
        }
        materiauxClones.Clear();
    }

    private static bool EstMateriauArmure(string nom)
    {
        for (int i = 0; i < PrefixesArmure.Length; i++)
        {
            if (nom.StartsWith(PrefixesArmure[i], System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static void LireReglagesVariante(VarianteArmure variante, out Color couleur, out float luminosite)
    {
        switch (variante)
        {
            case VarianteArmure.BleuIndigo:
                couleur = new Color(0.16f, 0.38f, 0.92f, 1f);
                luminosite = 1.05f;
                break;
            case VarianteArmure.NoirEtOr:
                couleur = new Color(0.14f, 0.15f, 0.20f, 1f);
                luminosite = 0.72f;
                break;
            case VarianteArmure.BlancEtArgent:
                couleur = new Color(0.88f, 0.91f, 0.96f, 1f);
                luminosite = 1.35f;
                break;
            default:
                couleur = new Color(1f, 1f, 1f, 0f);
                luminosite = 1f;
                break;
        }
    }
}
