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

    private readonly Dictionary<Material, Material> materiauxClones = new();
    private Material[] materiauxOrigine;
    private Material[] materiauxTeintes;
    private VarianteArmure varianteCourante = VarianteArmure.RougeOriginal;

    private void Awake()
    {
        if (surface == null)
            surface = GetComponentInChildren<SkinnedMeshRenderer>();
        if (surface != null)
            materiauxOrigine = surface.sharedMaterials;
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
        if (surface == null || materiauxOrigine == null || varianteCourante == variante) return;

        if (variante == VarianteArmure.RougeOriginal)
        {
            surface.sharedMaterials = materiauxOrigine;
            varianteCourante = variante;
            return;
        }

        if (materiauxTeintes == null)
            CreerMateriauxTeintes();
        LireReglagesVariante(variante, out Color couleur, out float luminosite);
        foreach (Material copie in materiauxClones.Values)
        {
            copie.SetColor(PropCouleurVariante, couleur);
            copie.SetFloat(PropLuminositeVariante, luminosite);
        }
        if (varianteCourante == VarianteArmure.RougeOriginal)
            surface.sharedMaterials = materiauxTeintes;
        varianteCourante = variante;
    }

    private void CreerMateriauxTeintes()
    {
        materiauxTeintes = (Material[])materiauxOrigine.Clone();
        for (int i = 0; i < materiauxOrigine.Length; i++)
        {
            Material original = materiauxOrigine[i];
            if (original == null || !EstMateriauArmure(original.name) || !original.HasProperty(PropCouleurVariante))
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
        if (surface != null && materiauxOrigine != null && varianteCourante != VarianteArmure.RougeOriginal)
            surface.sharedMaterials = materiauxOrigine;
        foreach (Material copie in materiauxClones.Values)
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
                couleur = new Color(0.27f, 0.44f, 0.84f, 1f);
                luminosite = 1.9f;
                break;
            case VarianteArmure.NoirEtOr:
                couleur = new Color(0.34f, 0.37f, 0.43f, 1f);
                luminosite = 1.04f;
                break;
            case VarianteArmure.BlancEtArgent:
                couleur = new Color(0.91f, 0.94f, 1f, 1f);
                luminosite = 3.25f;
                break;
            default:
                couleur = new Color(1f, 1f, 1f, 0f);
                luminosite = 1f;
                break;
        }
    }
}
