using System;
using UnityEngine;

// La scène de combat porte les correspondances PAL. Les décors et leurs collisions restent indépendants.
[DisallowMultipleComponent]
public sealed class AmbianceArene : MonoBehaviour
{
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

    [SerializeField] private Profil[] arenes;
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
        profil = Array.Find(arenes, p => p.nomPrefab == arene.name);
        if (profil == null || !isActiveAndEnabled) return;

        match = GetComponent<BattleManager>();
        vue = Camera.main.transform;
        effets = gameObject.AddComponent<AudioSource>();
        effets.playOnAwake = false;

        // Un même départ DSP garde les canaux gauche et droit synchronisés.
        foreach (Piste piste in profil.pistes)
        {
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

        double depart = AudioSettings.dspTime + 0.1;
        foreach (Piste piste in profil.pistes)
            piste.lecteur.Jouer(piste.boucle, depart);

        bleu = joueurBleu.gameObject.AddComponent<SonsSurface>();
        rouge = joueurRouge.gameObject.AddComponent<SonsSurface>();
        bleu.Configurer(profil.terrain, arene);
        rouge.Configurer(profil.terrain, arene);
        ActualiserVolumes();
    }

    private void Update()
    {
        if (profil == null) return;
        if (match.MatchTermine)
        {
            enabled = false;
            return;
        }
        ActualiserVolumes();
    }

    private void ActualiserVolumes()
    {
        float gain = Time.timeScale == 0f ? facteurPause : 1f;
        effets.volume = volumeAmbiance * gain;
        bleu.Volume = rouge.Volume = volumeContacts * gain;
        foreach (Piste piste in profil.pistes)
        {
            float direction = piste.axeZ * vue.forward.z < 0f ? 0.01f : 1f;
            piste.lecteur.DefinirAttenuation(volumeAmbiance * gain * direction);
        }
    }

    private void FixedUpdate()
    {
        // Départs ponctuels du rejeu des Ruines. La fin de la séquence ne relance rien.
        if (profil == null || prochainEffet >= profil.effets.Length) return;
        if (++tick >= profil.effets[prochainEffet].tick)
            effets.PlayOneShot(profil.effets[prochainEffet++].son);
    }

    private void OnDisable()
    {
        if (profil == null) return;
        foreach (Piste piste in profil.pistes)
            if (piste.lecteur != null) piste.lecteur.Arreter();
        if (effets != null) effets.Stop();
        if (bleu != null) bleu.enabled = false;
        if (rouge != null) rouge.enabled = false;
    }
}
