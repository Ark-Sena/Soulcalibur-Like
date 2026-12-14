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

public enum VarianteArmure
{
    RougeOriginal,
    BleuIndigo,
    NoirEtOr,
    BlancEtArgent
}

// Choix du combat conservés entre les scènes de la session.
public static class GameModeSelection
{
    private static ParcoursArcade parcoursActif;

    public static GameMode ModeChoisi { get; set; } = GameMode.Versus;
    public static TrainingBehavior? ComportementChoisi { get; set; }
    public static Arena AreneChoisie { get; set; }
    public static VarianteArmure VarianteJoueur1 { get; set; } = VarianteArmure.RougeOriginal;
    public static VarianteArmure VarianteJoueur2 { get; set; } = VarianteArmure.BleuIndigo;
    public static DifficulteIA Difficulte { get; set; } = DifficulteIA.Normal;
    public static ProfilIA ProfilActif { get; set; }
    public static bool ContreIA => ModeChoisi == GameMode.VsCpu || ModeChoisi == GameMode.Arcade;
    public static IReadOnlyList<ParcoursArcade.Etape> Stages { get; private set; } = System.Array.Empty<ParcoursArcade.Etape>();
    public static int IndexStage { get; private set; }
    public static int Continues { get; private set; }
    public static bool DernierStage => Stages.Count > 0 && IndexStage == Stages.Count - 1;
    public static string TitreStage => Stages.Count == 0 ? "STAGE 1/5" : Stages[IndexStage].Titre;

    public static void AjusterArmureArcade()
    {
        if (VarianteJoueur2 == VarianteJoueur1)
            VarianteJoueur2 = VarianteJoueur1 == VarianteArmure.BleuIndigo
                ? VarianteArmure.RougeOriginal : VarianteArmure.BleuIndigo;
    }

    public static bool LancerArcade(ParcoursArcade parcours) => CommencerArcade(parcours, VarianteJoueur2);

    public static bool RejouerArcade() => CommencerArcade(parcoursActif, null);

    private static bool CommencerArcade(ParcoursArcade parcours, VarianteArmure? apercu)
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

    public static string NomVariante(VarianteArmure variante) => variante switch
    {
        VarianteArmure.BleuIndigo => "Bleu indigo",
        VarianteArmure.NoirEtOr => "Noir et or",
        VarianteArmure.BlancEtArgent => "Blanc et argent",
        _ => "Rouge 1P"
    };

    public static Color CouleurPastille(VarianteArmure variante) => variante switch
    {
        VarianteArmure.BleuIndigo => new Color(0.18f, 0.42f, 0.92f, 1f),
        VarianteArmure.NoirEtOr => new Color(0.16f, 0.16f, 0.20f, 1f),
        VarianteArmure.BlancEtArgent => new Color(0.86f, 0.89f, 0.94f, 1f),
        _ => new Color(0.78f, 0.16f, 0.14f, 1f)
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reinitialiser()
    {
        ModeChoisi = GameMode.Versus;
        ComportementChoisi = null;
        AreneChoisie = null;
        VarianteJoueur1 = VarianteArmure.RougeOriginal;
        VarianteJoueur2 = VarianteArmure.BleuIndigo;
        Difficulte = DifficulteIA.Normal;
        ProfilActif = null;
        parcoursActif = null;
        Stages = System.Array.Empty<ParcoursArcade.Etape>();
        IndexStage = 0;
        Continues = 0;
    }
}
