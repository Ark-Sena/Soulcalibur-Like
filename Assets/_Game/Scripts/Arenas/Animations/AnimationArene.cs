using System;
using System.Collections.Generic;
using UnityEngine;

// Cadence les effets visuels du décor à 50 Hz. Les clips restent lus par les composants Animation.
[DisallowMultipleComponent]
[DefaultExecutionOrder(60)] // Après la caméra, pour les éléments orientés vers elle.
public abstract class AnimationArene : MonoBehaviour
{
    [Serializable]
    protected struct Defilement
    {
        public Renderer cible;
        public Vector2 echelle;
        public Vector2 vitesse;
    }

    [Serializable]
    protected struct Atlas
    {
        public Renderer cible;
        [Min(0)] public float imagesParSeconde;
        [Range(0, 31)] public int imageInitiale;
    }

    [Serializable]
    protected struct Pulsation
    {
        public Renderer cible;
        public float rapide;
        public float lente;
        [Range(0f, 1f), Tooltip("Décalage initial de la pulsation en secondes.")]
        public float phase;
    }

    [Serializable]
    protected struct Trajet
    {
        public Renderer cible;
        public Vector3 depart;
        public Vector3 vitesse;
        [Min(0.02f)] public float duree;
        [Min(0)] public float fondu;
        public float decalage;
    }

    private const double FrequencePal = 50d;
    private const int ColonnesAtlas = 8;
    private const int LignesAtlas = 4;
    private const int ImagesAtlas = ColonnesAtlas * LignesAtlas;
    private const float FrequencePulsationRapide = 10f;

    private static readonly int Texture = Shader.PropertyToID("_BaseMap_ST");
    private static readonly int Intensite = Shader.PropertyToID("_EffectIntensity");
    private static readonly int Opacite = Shader.PropertyToID("_EffectAlpha");

    private readonly Dictionary<Renderer, Pose> posesInitiales = new();
    private MaterialPropertyBlock proprietes;
    private double debut;

    protected abstract void Animer(float temps);

    private void OnEnable()
    {
        proprietes ??= new MaterialPropertyBlock();
        debut = Time.timeAsDouble;
        Animer(0f);
    }

    private void LateUpdate()
    {
        double temps = Time.timeAsDouble - debut;
        Animer((float)(Math.Floor(temps * FrequencePal) / FrequencePal));
    }

    private void OnDisable()
    {
        foreach (var (cible, pose) in posesInitiales)
        {
            if (!cible) continue;
            cible.SetPropertyBlock(null);
            cible.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
        }
        posesInitiales.Clear();
    }

    // Plusieurs effets peuvent se superposer sur un même objet, par exemple un atlas et un fondu.
    private void Preparer(Renderer cible)
    {
        if (!posesInitiales.ContainsKey(cible))
            posesInitiales.Add(cible, new Pose(cible.transform.localPosition, cible.transform.localRotation));

        cible.GetPropertyBlock(proprietes);
    }

    protected void Defiler(Defilement[] textures, float temps)
    {
        if (textures == null) return;
        foreach (var texture in textures)
        {
            if (texture.cible == null) continue;
            var vitesse = texture.vitesse;
            var taille = texture.echelle;
            float u = Mathf.Repeat(vitesse.x * temps, 1f);
            float v = 1f - taille.y - Mathf.Repeat(vitesse.y * temps, 1f);
            Preparer(texture.cible);
            proprietes.SetVector(Texture, new Vector4(taille.x, taille.y, u, v));
            texture.cible.SetPropertyBlock(proprietes);
        }
    }

    // Seuls les atlas 8 × 4 sont pilotés ici. Les autres formats ont déjà leur clip Unity.
    protected void LireAtlas(Atlas[] atlas, float temps)
    {
        if (atlas == null) return;
        foreach (var sequence in atlas)
        {
            if (sequence.cible == null) continue;
            int image = (sequence.imageInitiale + Mathf.FloorToInt(temps * sequence.imagesParSeconde)) % ImagesAtlas;
            float u = (image % ColonnesAtlas) / (float)ColonnesAtlas;
            float v = (LignesAtlas - 1 - image / ColonnesAtlas) / (float)LignesAtlas;
            Preparer(sequence.cible);
            proprietes.SetVector(Texture, new Vector4(1f / ColonnesAtlas, 1f / LignesAtlas, u, v));
            sequence.cible.SetPropertyBlock(proprietes);
        }
    }

    protected void Pulser(Pulsation[] halos, float temps)
    {
        if (halos == null) return;
        foreach (var halo in halos)
        {
            if (halo.cible == null) continue;
            float t = temps + halo.phase;
            float rapide = Mathf.Sin(2f * Mathf.PI * FrequencePulsationRapide * t);
            float lente = Mathf.Sin(2f * Mathf.PI * t);
            float valeur = 1f + halo.rapide * rapide + halo.lente * lente;
            Preparer(halo.cible);
            proprietes.SetFloat(Intensite, Mathf.Max(0f, valeur));
            halo.cible.SetPropertyBlock(proprietes);
        }
    }

    protected void Deplacer(Trajet[] trajets, float temps)
    {
        if (trajets == null) return;
        foreach (var trajet in trajets)
        {
            if (trajet.cible == null || trajet.duree <= 0f) continue;
            float phase = Mathf.Repeat(temps + trajet.decalage, trajet.duree);
            float bord = Mathf.Min(phase, trajet.duree - phase);
            float alpha = trajet.fondu > 0f ? Mathf.Clamp01(bord / trajet.fondu) : 1f;
            Preparer(trajet.cible);
            trajet.cible.transform.localPosition = trajet.depart + trajet.vitesse * phase;
            proprietes.SetFloat(Opacite, alpha);
            trajet.cible.SetPropertyBlock(proprietes);
        }
    }

    protected void OrienterVersCamera(Renderer[] elements)
    {
        if (elements == null) return;
        var cameraJeu = Camera.main;
        if (!cameraJeu) return;

        foreach (var element in elements)
        {
            if (element == null) continue;
            Vector3 direction = element.transform.position - cameraJeu.transform.position;
            if (direction.sqrMagnitude < 0.0001f) continue;
            Preparer(element);
            // Les textures d'effets sont orientées avec le bas vers l'axe local +Y.
            element.transform.rotation = Quaternion.LookRotation(direction, -cameraJeu.transform.up);
        }
    }
}
