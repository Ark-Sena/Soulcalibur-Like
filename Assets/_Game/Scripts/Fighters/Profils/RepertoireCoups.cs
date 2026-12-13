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

    [SerializeField] private Categorie[] categories;
    public int NombreCategories => categories.Length;
    public Categorie LireCategorie(int index) => categories[index];
}

