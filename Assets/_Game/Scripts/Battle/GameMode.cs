using UnityEngine;

public enum GameMode
{
    Versus,
    Training
}

// Choix du combat conservés entre les scènes de la session.
public static class GameModeSelection
{
    public static GameMode ModeChoisi { get; set; } = GameMode.Versus;
    public static TrainingBehavior? ComportementChoisi { get; set; }
    public static Arena AreneChoisie { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reinitialiser()
    {
        ModeChoisi = GameMode.Versus;
        ComportementChoisi = null;
        AreneChoisie = null;
    }
}
