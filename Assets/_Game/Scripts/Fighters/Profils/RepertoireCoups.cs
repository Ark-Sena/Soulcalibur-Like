using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Répertoire de coups")]
public class RepertoireCoups : ScriptableObject
{
    [Serializable]
    public struct Coup
    {
        public string nom;
        public string soulcalibur;
        public string xbox;
        public string hauteurs;
    }

    [Serializable]
    public struct Categorie
    {
        public string nom;
        public Coup[] coups;
    }

    [SerializeField] private Categorie[] categories = Array.Empty<Categorie>();

    public int NombreCategories => categories != null ? categories.Length : 0;

    public int NombreTotalCoups
    {
        get
        {
            if (categories == null) return 0;
            int total = 0;
            for (int i = 0; i < categories.Length; i++)
                if (categories[i].coups != null) total += categories[i].coups.Length;
            return total;
        }
    }

    public Categorie LireCategorie(int index) => categories[index];
}
