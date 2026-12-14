using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Catalogue des armures")]
public sealed class CatalogueArmures : ScriptableObject
{
    [Serializable]
    public struct Coloris
    {
        public string nom;
        public Color couleurPastille;
        public Color couleurPastilleSecondaire;
        public bool utiliseTextureOrigine;

        [Header("Plaques")]
        public Color teinteShader;
        [Min(0.01f)] public float luminosite;
        [Range(0f, 1f)] public float metallique;

        [Header("Tissu et laçages")]
        [Tooltip("Une teinte transparente reprend la couleur et la luminosité des plaques.")]
        public Color teinteTissu;
        [Min(0.01f)] public float luminositeTissu;
    }

    [SerializeField] private Coloris[] coloris = Array.Empty<Coloris>();

    public int Nombre => coloris.Length;

    public int Borner(int index) => Mathf.Clamp(index, 0, Mathf.Max(0, Nombre - 1));

    public Coloris Lire(int index) => Nombre == 0 ? default : coloris[Borner(index)];

    private void OnValidate()
    {
        for (int i = 0; i < Nombre; i++)
        {
            // Une ligne dupliquée ne doit pas créer un second original.
            coloris[i].utiliseTextureOrigine = i == 0;
            if (coloris[i].luminositeTissu <= 0f) coloris[i].luminositeTissu = 1f;
        }
    }
}
