using UnityEngine;

public enum GameMode
{
    Versus,
    Training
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
    public static GameMode ModeChoisi { get; set; } = GameMode.Versus;
    public static TrainingBehavior? ComportementChoisi { get; set; }
    public static Arena AreneChoisie { get; set; }
    public static VarianteArmure VarianteJoueur1 { get; set; } = VarianteArmure.RougeOriginal;
    public static VarianteArmure VarianteJoueur2 { get; set; } = VarianteArmure.BleuIndigo;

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
    private static void Reinitialiser()
    {
        ModeChoisi = GameMode.Versus;
        ComportementChoisi = null;
        AreneChoisie = null;
        VarianteJoueur1 = VarianteArmure.RougeOriginal;
        VarianteJoueur2 = VarianteArmure.BleuIndigo;
    }
}
