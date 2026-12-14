using System.Collections.Generic;
using UnityEngine;

public enum GameMode
{
    Versus = 0,
    Training = 1,
    VsCpu = 2,
    Arcade = 3
}

public enum DifficulteIA
{
    Facile,
    Normal,
    Difficile
}

// Choix du combat conservés entre les scènes de la session.
public static class GameModeSelection
{
    private static ParcoursArcade parcoursActif;

    public static GameMode ModeChoisi { get; set; } = GameMode.Versus;
    public static TrainingBehavior? ComportementChoisi { get; set; }
    public static Arena AreneChoisie { get; set; }
    public static int VarianteJoueur1 { get; private set; }
    public static int VarianteJoueur2 { get; private set; } = 1;
    public static DifficulteIA Difficulte { get; set; } = DifficulteIA.Normal;
    public static ProfilIA ProfilActif { get; set; }
    public static bool ContreIA => ModeChoisi == GameMode.VsCpu || ModeChoisi == GameMode.Arcade;
    public static IReadOnlyList<ParcoursArcade.Etape> Stages { get; private set; } = System.Array.Empty<ParcoursArcade.Etape>();
    public static int IndexStage { get; private set; }
    public static int Continues { get; private set; }
    public static bool DernierStage => Stages.Count > 0 && IndexStage == Stages.Count - 1;
    public static string TitreStage => Stages.Count == 0 ? "STAGE 1/5" : Stages[IndexStage].Titre;

    public static void ChoisirArmures(CatalogueArmures catalogue, int joueur1, int joueur2)
    {
        VarianteJoueur1 = catalogue.Borner(joueur1);
        VarianteJoueur2 = catalogue.Borner(joueur2);
        if (ModeChoisi == GameMode.Arcade && catalogue.Nombre > 1 && VarianteJoueur1 == VarianteJoueur2)
            VarianteJoueur2 = (VarianteJoueur1 + 1) % catalogue.Nombre;
    }

    public static bool LancerArcade(ParcoursArcade parcours) => CommencerArcade(parcours, VarianteJoueur2);

    public static bool RejouerArcade() => CommencerArcade(parcoursActif, null);

    private static bool CommencerArcade(ParcoursArcade parcours, int? apercu)
    {
        if (parcours == null) return false;
        ParcoursArcade.Etape[] stages = parcours.Tirer(VarianteJoueur1, apercu);
        if (stages.Length == 0) return false;

        ModeChoisi = GameMode.Arcade;
        ComportementChoisi = null;
        parcoursActif = parcours;
        Stages = stages;
        Continues = 0;
        ChoisirStage(0);
        return true;
    }

    public static bool StageSuivant()
    {
        if (ModeChoisi != GameMode.Arcade || IndexStage + 1 >= Stages.Count) return false;
        ChoisirStage(IndexStage + 1);
        return true;
    }

    public static bool ContinuerArcade()
    {
        if (ModeChoisi != GameMode.Arcade || Stages.Count == 0) return false;
        Continues++;
        ChoisirStage(IndexStage);
        return true;
    }

    private static void ChoisirStage(int index)
    {
        IndexStage = index;
        ParcoursArcade.Etape stage = Stages[index];
        AreneChoisie = stage.Arene;
        VarianteJoueur2 = stage.Armure;
        ProfilActif = stage.Profil;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reinitialiser()
    {
        ModeChoisi = GameMode.Versus;
        ComportementChoisi = null;
        AreneChoisie = null;
        VarianteJoueur1 = 0;
        VarianteJoueur2 = 1;
        Difficulte = DifficulteIA.Normal;
        ProfilActif = null;
        parcoursActif = null;
        Stages = System.Array.Empty<ParcoursArcade.Etape>();
        IndexStage = 0;
        Continues = 0;
    }
}
