using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Audio/Banque audio combat")]
public sealed class BanqueAudioCombat : ScriptableObject
{
    [Serializable]
    public struct MusiqueBoucle
    {
        public AudioClip clip;
        [Min(0)] public int debutBoucleEchantillons;
        [Min(0)] public int finBoucleEchantillons;
        [Range(0f, 1f)] public float volume;
    }

    [Header("Musiques")]
    public MusiqueBoucle musiqueMenu = new MusiqueBoucle
    {
        debutBoucleEchantillons = 69056,
        finBoucleEchantillons = 729028,
        volume = 0.55f
    };
    public MusiqueBoucle musiqueKaminoi = new MusiqueBoucle
    {
        debutBoucleEchantillons = 385024,
        finBoucleEchantillons = 3559402,
        volume = 0.50f
    };
    public AudioClip musiqueVictoire;
    public AudioClip jingleVersus;
    [Range(0f, 1f)] public float volumeMusiqueVictoire = 0.60f;

    [Header("Annonceur")]
    public AudioClip battle;
    public AudioClip chiffre1;
    public AudioClip chiffre2;
    public AudioClip chiffre3;
    public AudioClip finalBattle;
    public AudioClip fight;
    public AudioClip ko;
    public AudioClip doubleKo;
    public AudioClip draw;
    public AudioClip ringOut;
    public AudioClip timeOver;
    public AudioClip perfect;
    public AudioClip mitsurugi;
    public AudioClip wins;
    [Range(0f, 1f)] public float volumeAnnonceur = 0.90f;

    [Header("Menus")]
    public AudioClip uiCurseur;
    public AudioClip uiValider;
    public AudioClip uiRetour;
    public AudioClip uiPause;
    public AudioClip uiChangementPage;
    public AudioClip uiTransition;
    public AudioClip uiChangerCostume;
    public AudioClip uiConfirmerSelection;
    public AudioClip uiTransitionApresSelection;
    [Range(0f, 1f)] public float volumeMenus = 0.75f;

    [Header("SFX Arme et combat")]
    public AudioClip[] balancementsLame = Array.Empty<AudioClip>();
    public AudioClip coupDePied;
    public AudioClip fourreauRelic;
    public AudioClip maniementGarde;
    public AudioClip imparableFlamme;
    public AudioClip impactLameLeger;
    public AudioClip impactLameLourd;
    public AudioClip impactMist;
    public AudioClip impactPied;
    public AudioClip impactVariante;
    public AudioClip gardeLame;
    public AudioClip gardePied;
    public AudioClip paradeDeviation;
    public AudioClip rejetDeviation;
    public AudioClip saisie;
    public AudioClip dechoppe;
    public AudioClip[] chutesSol = Array.Empty<AudioClip>();
    [Range(0f, 1f)] public float volumeCombat = 0.85f;

    [Header("Voix japonaises de Mitsurugi")]
    public AudioClip[] voixAttaqueLegere = Array.Empty<AudioClip>();
    public AudioClip[] voixAttaqueLourde = Array.Empty<AudioClip>();
    public AudioClip voixPostureMist;
    public AudioClip voixPostureFullMoon;
    public AudioClip voixParade;
    public AudioClip voixProjectionA;
    public AudioClip voixProjectionB;
    public AudioClip[] voixDegats = Array.Empty<AudioClip>();
    public AudioClip voixKO;
    public AudioClip[] voixIntro = Array.Empty<AudioClip>();
    public AudioClip[] voixVictoire = Array.Empty<AudioClip>();
    [Range(0f, 1f)] public float volumeVoix = 0.85f;

    public static AudioClip ChoisirSansRepetition(AudioClip[] clips, ref int dernierIndex)
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1)
        {
            dernierIndex = 0;
            return clips[0];
        }

        int index = UnityEngine.Random.Range(0, clips.Length);
        if (index == dernierIndex)
            index = (index + 1) % clips.Length;
        dernierIndex = index;
        return clips[index];
    }
}
