using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Parcours Arcade")]
public sealed class ParcoursArcade : ScriptableObject
{
    public const int NombreStages = 5;

    [SerializeField] private CatalogueArmures catalogue;
    [SerializeField] private Arena[] arenes = new Arena[20];
    [SerializeField] private Arena finale;
    [SerializeField] private ProfilIA[] profils = new ProfilIA[NombreStages];
    [SerializeField] private string[] titres = { "STAGE 1/5", "STAGE 2/5", "STAGE 3/5", "STAGE 4/5", "STAGE 5/5" };

    public readonly struct Etape
    {
        public readonly Arena Arene;
        public readonly int Armure;
        public readonly ProfilIA Profil;
        public readonly string Titre;

        public Etape(Arena arene, int armure, ProfilIA profil, string titre)
        {
            Arene = arene;
            Armure = armure;
            Profil = profil;
            Titre = titre;
        }
    }

    public Etape[] Tirer(int joueur, int? premierCpu = null)
    {
        var disponibles = new List<Arena>();
        foreach (Arena arene in arenes)
        {
            if (arene != null && arene != finale && !disponibles.Contains(arene))
                disponibles.Add(arene);
        }

        if (catalogue == null || catalogue.Nombre <= NombreStages ||
            finale == null || disponibles.Count < NombreStages - 1 ||
            profils.Length != NombreStages || titres.Length != NombreStages)
            return System.Array.Empty<Etape>();

        var armures = TirerArmures(catalogue.Borner(joueur), premierCpu);
        var stages = new Etape[NombreStages];
        for (int i = 0; i < NombreStages; i++)
        {
            if (profils[i] == null || string.IsNullOrWhiteSpace(titres[i]))
                return System.Array.Empty<Etape>();

            Arena arene = finale;
            if (i < NombreStages - 1)
            {
                int index = Random.Range(0, disponibles.Count);
                arene = disponibles[index];
                disponibles.RemoveAt(index);
            }

            stages[i] = new Etape(arene, armures[i], profils[i], titres[i]);
        }
        return stages;
    }

    private List<int> TirerArmures(int joueur, int? premierCpu)
    {
        var armures = new List<int>();
        for (int i = 0; i < catalogue.Nombre; i++)
            if (i != joueur) armures.Add(i);

        // Le premier adversaire conserve la couleur visible sur l’écran de sélection.
        int apercu = armures.IndexOf(premierCpu ?? -1);
        for (int i = 0; i < NombreStages; i++)
        {
            int index = i == 0 && apercu >= 0 ? apercu : Random.Range(i, armures.Count);
            (armures[i], armures[index]) = (armures[index], armures[i]);
        }
        return armures;
    }
}
