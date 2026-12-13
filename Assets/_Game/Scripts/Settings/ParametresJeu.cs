using System;
using UnityEngine;

public static class ParametresJeu
{
    private const string CleFps = "ParametresJeu.LimiteFps";
    private const string CleVSync = "ParametresJeu.VSync";
    private const string CleVibrations = "ParametresJeu.Vibrations";

    public static int LimiteFps { get; private set; } = -1;
    public static bool VSync { get; private set; }
    public static bool Vibrations { get; private set; } = true;
    public static event Action VibrationsModifiees;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReinitialiserEvenements() => VibrationsModifiees = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Charger()
    {
        LimiteFps = ValiderLimiteFps(PlayerPrefs.GetInt(CleFps, Application.targetFrameRate));
        VSync = PlayerPrefs.GetInt(CleVSync, QualitySettings.vSyncCount > 0 ? 1 : 0) != 0;
        Vibrations = PlayerPrefs.GetInt(CleVibrations, 1) != 0;
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = LimiteFps;
    }

    public static void DefinirLimiteFps(int limite)
    {
        LimiteFps = ValiderLimiteFps(limite);
        Application.targetFrameRate = LimiteFps;
        Enregistrer(CleFps, LimiteFps);
    }

    public static void DefinirVSync(bool active)
    {
        VSync = active;
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Enregistrer(CleVSync, VSync ? 1 : 0);
    }

    public static void DefinirVibrations(bool actives)
    {
        if (Vibrations == actives) return;
        Vibrations = actives;
        Enregistrer(CleVibrations, Vibrations ? 1 : 0);
        VibrationsModifiees?.Invoke();
    }

    public static readonly int[] PaliersFps = { 60, 120, 144, -1 };

    public static int LimiteFpsSuivante()
    {
        int index = Array.IndexOf(PaliersFps, LimiteFps);
        return PaliersFps[(index + 1) % PaliersFps.Length];
    }

    private static int ValiderLimiteFps(int valeur) => Array.IndexOf(PaliersFps, valeur) >= 0 ? valeur : -1;

    private static void Enregistrer(string cle, int valeur)
    {
        PlayerPrefs.SetInt(cle, valeur);
        PlayerPrefs.Save();
    }
}
