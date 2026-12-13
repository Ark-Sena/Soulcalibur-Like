using System;
using UnityEngine;

// Joue une musique avec boucle continue calée à l'échantillon près (intro puis boucle).
[DisallowMultipleComponent]
public sealed class LecteurMusiqueBoucle : MonoBehaviour
{
    private const double DelaiPlanification = 0.05;
    private const int TailleBloc = 16384;

    private AudioSource source;
    private AudioSource sourceBoucle;
    private AudioClip clipBoucle;
    private BanqueAudioCombat.MusiqueBoucle pisteBoucle;
    private float volumeCible = 0.5f;
    private float facteurAttenuation = 1f;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        sourceBoucle = gameObject.AddComponent<AudioSource>();
        sourceBoucle.playOnAwake = false;
        sourceBoucle.spatialBlend = 0f;
        sourceBoucle.loop = true;
    }

    public void Jouer(BanqueAudioCombat.MusiqueBoucle piste, double debutIntro = 0)
    {
        if (piste.clip == null)
        {
            Arreter();
            return;
        }

        if (source.clip == piste.clip && (source.isPlaying || sourceBoucle.isPlaying)) return;

        if (piste.clip.loadState == AudioDataLoadState.Unloaded)
            piste.clip.LoadAudioData();

        Arreter();
        source.clip = piste.clip;
        source.timeSamples = 0;
        volumeCible = Mathf.Clamp01(piste.volume);
        ActualiserVolumes();

        if (!PreparerClipBoucle(piste))
        {
            source.loop = true;
            source.Play();
            return;
        }

        if (debutIntro <= 0) debutIntro = AudioSettings.dspTime + DelaiPlanification;
        double debutBoucle = debutIntro + (double)piste.debutBoucleEchantillons / piste.clip.frequency;
        if (piste.debutBoucleEchantillons > 0)
        {
            source.loop = false;
            source.PlayScheduled(debutIntro);
            source.SetScheduledEndTime(debutBoucle);
        }

        // Le moteur audio répète le segment PCM entier à partir du point de boucle, indépendamment des images.
        sourceBoucle.clip = clipBoucle;
        sourceBoucle.timeSamples = 0;
        sourceBoucle.PlayScheduled(debutBoucle);
    }

    // Copie la portion bouclée dans un AudioClip dédié pour éviter toute coupure au rebouclage.
    private bool PreparerClipBoucle(BanqueAudioCombat.MusiqueBoucle piste)
    {
        int debut = piste.debutBoucleEchantillons;
        int fin = piste.finBoucleEchantillons;
        if (debut < 0 || fin <= debut || fin > piste.clip.samples ||
            piste.clip.loadState != AudioDataLoadState.Loaded || piste.clip.loadType != AudioClipLoadType.DecompressOnLoad)
            return false;

        if (clipBoucle != null && pisteBoucle.clip == piste.clip &&
            pisteBoucle.debutBoucleEchantillons == debut && pisteBoucle.finBoucleEchantillons == fin)
            return true;

        LibererClipBoucle();
        int canaux = piste.clip.channels;
        int longueur = fin - debut;
        AudioClip segment = AudioClip.Create($"{piste.clip.name} (boucle)", longueur, canaux, piste.clip.frequency, false);
        float[] tampon = new float[Mathf.Min(TailleBloc, longueur) * canaux];
        for (int position = 0; position < longueur; position += TailleBloc)
        {
            Span<float> bloc = tampon.AsSpan(0, Mathf.Min(TailleBloc, longueur - position) * canaux);
            if (!piste.clip.GetData(bloc, debut + position) || !segment.SetData(bloc, position))
            {
                Destroy(segment);
                return false;
            }
        }

        clipBoucle = segment;
        pisteBoucle = piste;
        return true;
    }

    public void JouerUneFois(AudioClip clip, float volume)
    {
        if (clip == null) return;
        Arreter();
        LibererClipBoucle();
        source.loop = false;
        source.clip = clip;
        volumeCible = Mathf.Clamp01(volume);
        ActualiserVolumes();
        source.timeSamples = 0;
        source.Play();
    }

    public void DefinirAttenuation(float facteur)
    {
        facteurAttenuation = Mathf.Clamp01(facteur);
        ActualiserVolumes();
    }

    private void ActualiserVolumes()
    {
        float volume = volumeCible * facteurAttenuation;
        if (source != null) source.volume = volume;
        if (sourceBoucle != null) sourceBoucle.volume = volume;
    }

    public void Arreter()
    {
        if (source != null) source.Stop();
        if (sourceBoucle != null) sourceBoucle.Stop();
    }

    private void LibererClipBoucle()
    {
        if (clipBoucle == null) return;
        if (sourceBoucle != null) sourceBoucle.clip = null;
        Destroy(clipBoucle);
        clipBoucle = null;
        pisteBoucle = default;
    }

    private void OnDestroy()
    {
        Arreter();
        LibererClipBoucle();
    }
}
