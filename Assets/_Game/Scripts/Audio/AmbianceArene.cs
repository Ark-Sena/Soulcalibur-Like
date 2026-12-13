using System;
using UnityEngine;

// Associe chaque arène à ses boucles d'ambiance et à ses sons de surface.
[DisallowMultipleComponent]
public sealed class AmbianceArene : MonoBehaviour
{
    private const double DelaiSynchronisationDsp = 0.1;
    private const float AttenuationDosCamera = 0.01f;

    [Serializable]
    private class Piste
    {
        public BanqueAudioCombat.MusiqueBoucle boucle;
        [Range(-1f, 1f)] public float panoramique;
        public Vector3 position;
        [Min(0f)] public float portee;
        [Range(-1, 1)] public int axeZ;

        [NonSerialized] public LecteurMusiqueBoucle lecteur;
    }

    [Serializable]
    private struct Effet
    {
        [Min(0)] public int tick;
        public AudioClip son;
    }

    [Serializable]
    private class Profil
    {
        public string nomPrefab;
        public Piste[] pistes;
        public Effet[] effets;
        public SonsSurface.Terrain terrain;
    }

    [SerializeField] private Profil[] arenes = Array.Empty<Profil>();
    [SerializeField, Range(0f, 1f)] private float volumeAmbiance = 0.12f;
    [SerializeField, Range(0f, 1f)] private float volumeContacts = 0.24f;
    [SerializeField, Range(0f, 1f)] private float facteurPause = 0.35f;

    private Profil profil;
    private BattleManager match;
    private Transform vue;
    private AudioSource effets;
    private SonsSurface bleu, rouge;
    private int tick, prochainEffet;

    public void Jouer(Arena arene, Transform joueurBleu, Transform joueurRouge)
    {
        if (arene == null || arenes == null || !isActiveAndEnabled) return;
        profil = Array.Find(arenes, p => p != null && p.nomPrefab == arene.name);
        if (profil == null) return;

        match = GetComponent<BattleManager>();
        Camera cameraPrincipale = Camera.main;
        vue = cameraPrincipale != null ? cameraPrincipale.transform : null;
        effets = gameObject.AddComponent<AudioSource>();
        effets.playOnAwake = false;

        // Un même départ DSP garde les canaux gauche et droit synchronisés.
        if (profil.pistes != null)
        {
            foreach (Piste piste in profil.pistes)
            {
                if (piste == null || piste.boucle.clip == null) continue;
                var objet = new GameObject(piste.boucle.clip.name);
                objet.transform.SetParent(transform, false);
                objet.transform.position = piste.position;
                piste.lecteur = objet.AddComponent<LecteurMusiqueBoucle>();
                foreach (AudioSource source in objet.GetComponents<AudioSource>())
                {
                    source.panStereo = piste.panoramique;
                    if (piste.portee <= 0f) continue;
                    source.spatialBlend = 1f;
                    source.minDistance = piste.portee;
                    source.dopplerLevel = 0f;
                }
            }

            double depart = AudioSettings.dspTime + DelaiSynchronisationDsp;
            foreach (Piste piste in profil.pistes)
                if (piste != null && piste.lecteur != null) piste.lecteur.Jouer(piste.boucle, depart);
        }

        if (joueurBleu != null)
        {
            bleu = joueurBleu.gameObject.AddComponent<SonsSurface>();
            bleu.Configurer(profil.terrain, arene);
        }
        if (joueurRouge != null)
        {
            rouge = joueurRouge.gameObject.AddComponent<SonsSurface>();
            rouge.Configurer(profil.terrain, arene);
        }
        ActualiserVolumes();
    }

    private void Update()
    {
        if (profil == null) return;
        if (match != null && match.MatchTermine)
        {
            enabled = false;
            return;
        }
        ActualiserVolumes();
    }

    private void ActualiserVolumes()
    {
        float gain = Time.timeScale == 0f ? facteurPause : 1f;
        if (effets != null) effets.volume = volumeAmbiance * gain;
        if (bleu != null) bleu.Volume = volumeContacts * gain;
        if (rouge != null) rouge.Volume = volumeContacts * gain;
        if (profil.pistes == null) return;

        float avantZ = vue != null ? vue.forward.z : 1f;
        foreach (Piste piste in profil.pistes)
        {
            if (piste == null || piste.lecteur == null) continue;
            float direction = piste.axeZ * avantZ < 0f ? AttenuationDosCamera : 1f;
            piste.lecteur.DefinirAttenuation(volumeAmbiance * gain * direction);
        }
    }

    private void FixedUpdate()
    {
        // Déclenche les effets sonores ponctuels de l'arène aux ticks programmés.
        if (profil == null || profil.effets == null || prochainEffet >= profil.effets.Length) return;
        if (++tick >= profil.effets[prochainEffet].tick)
        {
            AudioClip son = profil.effets[prochainEffet++].son;
            if (effets != null && son != null) effets.PlayOneShot(son);
        }
    }

    private void OnDisable()
    {
        if (profil == null) return;
        if (profil.pistes != null)
        {
            foreach (Piste piste in profil.pistes)
                if (piste != null && piste.lecteur != null) piste.lecteur.Arreter();
        }
        if (effets != null) effets.Stop();
        if (bleu != null) bleu.enabled = false;
        if (rouge != null) rouge.enabled = false;
    }
}
