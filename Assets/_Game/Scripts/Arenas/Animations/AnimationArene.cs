using System;
using System.Collections.Generic;
using UnityEngine;

// Une horloge PAL pour le décor. Les clips restent lus par les composants Animation.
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
        Animer((float)(Math.Floor(temps * 50) / 50));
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
        foreach (var texture in textures)
        {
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
        foreach (var sequence in atlas)
        {
            int image = (sequence.imageInitiale + Mathf.FloorToInt(temps * sequence.imagesParSeconde)) % 32;
            float u = (image % 8) / 8f;
            float v = (3 - image / 8) / 4f;
            Preparer(sequence.cible);
            proprietes.SetVector(Texture, new Vector4(1f / 8, 1f / 4, u, v));
            sequence.cible.SetPropertyBlock(proprietes);
        }
    }

    protected void Pulser(Pulsation[] halos, float temps)
    {
        foreach (var halo in halos)
        {
            float t = temps + halo.phase;
            float rapide = Mathf.Sin(2f * Mathf.PI * 10f * t);
            float lente = Mathf.Sin(2f * Mathf.PI * t);
            float valeur = 1f + halo.rapide * rapide + halo.lente * lente;
            Preparer(halo.cible);
            proprietes.SetFloat(Intensite, Mathf.Max(0f, valeur));
            halo.cible.SetPropertyBlock(proprietes);
        }
    }

    protected void Deplacer(Trajet[] trajets, float temps)
    {
        foreach (var trajet in trajets)
        {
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
        var cameraJeu = Camera.main;
        if (!cameraJeu) return;

        foreach (var element in elements)
        {
            Vector3 direction = element.transform.position - cameraJeu.transform.position;
            if (direction.sqrMagnitude < 0.0001f) continue;
            // Les images du lot PAL sont orientées avec le bas vers l’axe local +Y.
            element.transform.rotation = Quaternion.LookRotation(direction, -cameraJeu.transform.up);
        }
    }
}
