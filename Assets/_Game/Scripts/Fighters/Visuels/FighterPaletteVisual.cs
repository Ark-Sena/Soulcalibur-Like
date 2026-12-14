using System.Collections.Generic;
using UnityEngine;

// Applique la variante de couleur choisie sur les matériaux d'armure/tissu rouge sans toucher au prefab.
[DisallowMultipleComponent]
public sealed class FighterPaletteVisual : MonoBehaviour
{
    private static readonly int PropCouleurVariante = Shader.PropertyToID("_CouleurVarianteArmure");
    private static readonly int PropLuminositeVariante = Shader.PropertyToID("_LuminositeVariante");
    private static readonly int PropMetalliqueVariante = Shader.PropertyToID("_MetalliqueVariante");

    private static readonly string[] PrefixesPlaques =
    {
        "Mitsurugi_RedArmour01",
        "Mitsurugi_RedArmourTrim",
        "Mitsurugi_ArmourAtlas",
        "Mitsurugi_DarkTrousers"
    };

    private static readonly string[] PrefixesTissu =
    {
        "Mitsurugi_RedFabric",
        "Mitsurugi_RedLacing",
        "Mitsurugi_ChestLacing",
        "Mitsurugi_ArmourLacing"
    };

    [SerializeField] private CatalogueArmures catalogue;
    [SerializeField] private bool estJoueur2;
    [SerializeField] private SkinnedMeshRenderer surface;

    private readonly Dictionary<Material, Material> materiauxClones = new();
    private Material[] materiauxOrigine;
    private Material[] materiauxTeintes;
    private int varianteCourante = -1;

    private void Awake()
    {
        if (surface == null)
            surface = GetComponentInChildren<SkinnedMeshRenderer>();
        if (surface != null)
            materiauxOrigine = surface.sharedMaterials;
    }

    private void Start()
    {
        int variante = estJoueur2
            ? GameModeSelection.VarianteJoueur2
            : GameModeSelection.VarianteJoueur1;
        AppliquerVariante(variante);
    }

    public void AppliquerVariante(int index)
    {
        if (surface == null || materiauxOrigine == null || catalogue == null || catalogue.Nombre == 0) return;
        index = catalogue.Borner(index);
        if (varianteCourante == index) return;

        CatalogueArmures.Coloris choix = catalogue.Lire(index);
        if (choix.utiliseTextureOrigine)
        {
            if (varianteCourante >= 0) surface.sharedMaterials = materiauxOrigine;
        }
        else
        {
            if (materiauxTeintes == null) CreerMateriauxTeintes();
            foreach (var paire in materiauxClones)
            {
                bool tissu = Correspond(paire.Key.name, PrefixesTissu);
                bool teinteSeparee = tissu && choix.teinteTissu.a > 0.001f;
                Material copie = paire.Value;
                copie.SetColor(PropCouleurVariante, teinteSeparee ? choix.teinteTissu : choix.teinteShader);
                copie.SetFloat(PropLuminositeVariante, teinteSeparee ? choix.luminositeTissu : choix.luminosite);
                // Certains laçages possèdent aussi une carte de réflexion native.
                copie.SetFloat(PropMetalliqueVariante, tissu ? 0f : choix.metallique);
            }
            if (varianteCourante < 0 || catalogue.Lire(varianteCourante).utiliseTextureOrigine)
                surface.sharedMaterials = materiauxTeintes;
        }
        varianteCourante = index;
    }

    private void CreerMateriauxTeintes()
    {
        materiauxTeintes = (Material[])materiauxOrigine.Clone();
        for (int i = 0; i < materiauxOrigine.Length; i++)
        {
            Material original = materiauxOrigine[i];
            if (original == null || !original.HasProperty(PropCouleurVariante))
                continue;
            if (!Correspond(original.name, PrefixesPlaques) && !Correspond(original.name, PrefixesTissu))
                continue;

            if (!materiauxClones.TryGetValue(original, out Material copie))
            {
                copie = new Material(original) { hideFlags = HideFlags.DontSave };
                materiauxClones.Add(original, copie);
            }
            materiauxTeintes[i] = copie;
        }
    }

    private void OnDestroy()
    {
        if (surface != null && materiauxOrigine != null && materiauxTeintes != null)
            surface.sharedMaterials = materiauxOrigine;
        foreach (Material copie in materiauxClones.Values)
        {
            if (copie != null) Destroy(copie);
        }
        materiauxClones.Clear();
    }

    private static bool Correspond(string nom, string[] prefixes)
    {
        foreach (string prefixe in prefixes)
        {
            if (nom.StartsWith(prefixe, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
