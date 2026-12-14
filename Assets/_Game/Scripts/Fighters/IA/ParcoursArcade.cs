using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Parcours Arcade")]
public sealed class ParcoursArcade : ScriptableObject
{
    public const int NombreStages = 5;

    [SerializeField] private Arena[] arenes = new Arena[20];
    [SerializeField] private Arena finale;
    [SerializeField] private ProfilIA[] profils = new ProfilIA[NombreStages];
    [SerializeField] private string[] titres = { "STAGE 1/5", "STAGE 2/5", "STAGE 3/5", "STAGE 4/5", "STAGE 5/5" };

    public readonly struct Etape
    {
        public readonly Arena Arene;
        public readonly VarianteArmure Armure;
        public readonly ProfilIA Profil;
        public readonly string Titre;

        public Etape(Arena arene, VarianteArmure armure, ProfilIA profil, string titre)
        {
            Arene = arene;
            Armure = armure;
            Profil = profil;
            Titre = titre;
        }
    }

    public Etape[] Tirer(VarianteArmure joueur, VarianteArmure? premierCpu = null)
    {
        var disponibles = new List<Arena>();
        foreach (Arena arene in arenes)
        {
            if (arene != null && arene != finale && !disponibles.Contains(arene))
                disponibles.Add(arene);
        }

        if (finale == null || disponibles.Count < NombreStages - 1 ||
            profils.Length != NombreStages || titres.Length != NombreStages)
            return System.Array.Empty<Etape>();

        var armures = TirerArmures(joueur, premierCpu);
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

            stages[i] = new Etape(arene, armures[i % armures.Count], profils[i], titres[i]);
        }
        return stages;
    }

    // On utilise les trois autres couleurs avant de reprendre le cycle.
    private static List<VarianteArmure> TirerArmures(VarianteArmure joueur, VarianteArmure? premierCpu)
    {
        var armures = new List<VarianteArmure>();
        foreach (VarianteArmure couleur in System.Enum.GetValues(typeof(VarianteArmure)))
        {
            if (couleur != joueur) armures.Add(couleur);
        }

        int apercu = armures.IndexOf(premierCpu ?? joueur);
        for (int i = 0; i < armures.Count - 1; i++)
        {
            int index = i == 0 && apercu >= 0 ? apercu : Random.Range(i, armures.Count);
            (armures[i], armures[index]) = (armures[index], armures[i]);
        }
        return armures;
    }
}
