using UnityEngine;
using UnityEngine.Serialization;

namespace Kaminoi
{
    /// <summary>Anime les effets du décor de Kaminoi au rythme de 50 Hz.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Renderer))]
    [DefaultExecutionOrder(60)] // Les flammes suivent la pose affichée par BattleCamera (ordre 50).
    public sealed class KaminoiEffect : MonoBehaviour
    {
        [Header("Texture")]
        [SerializeField, FormerlySerializedAs("uvScale")] private Vector2 echelleTexture = Vector2.one;
        [SerializeField, FormerlySerializedAs("uvSpeed")] private Vector2 defilementTexture;

        [Header("Atlas animé")]
        [Tooltip("Une cadence supérieure à zéro utilise les 32 images de l’atlas.")]
        [SerializeField, FormerlySerializedAs("atlasFps")] private float imagesParSeconde;

        [Header("Orientation")]
        [SerializeField, FormerlySerializedAs("faceCamera")] private bool orienterVersCamera;

        [Header("Pulsation")]
        [SerializeField, FormerlySerializedAs("pulseFast")] private float amplitudeRapide;
        [SerializeField, FormerlySerializedAs("pulseSlow")] private float amplitudeLente;

        [Header("Déplacement et fondu")]
        [Tooltip("Durée en secondes. Zéro désactive le déplacement et le fondu.")]
        [SerializeField, FormerlySerializedAs("duration")] private float dureeCycle;
        [SerializeField, FormerlySerializedAs("fadeDuration")] private float dureeFondu;
        [SerializeField, FormerlySerializedAs("initialPhase")] private float decalageCycle;
        [SerializeField, FormerlySerializedAs("moveStart")] private Vector3 positionDepart;
        [SerializeField, FormerlySerializedAs("velocity")] private Vector3 vitesse;

        private Renderer meshRenderer;
        private MaterialPropertyBlock properties;
        private double startedAt;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private static readonly int Map = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int Intensity = Shader.PropertyToID("_EffectIntensity");
        private static readonly int Alpha = Shader.PropertyToID("_EffectAlpha");

        private void OnEnable()
        {
            meshRenderer = GetComponent<Renderer>();
            properties = new MaterialPropertyBlock();
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            startedAt = Time.timeAsDouble;
            Sample(0);
        }

        private void LateUpdate()
        {
            Sample(Time.timeAsDouble - startedAt);
        }

        // Les contrôles en éditeur peuvent échantillonner directement un instant du cycle.
        public void Sample(double elapsedSeconds)
        {
            if (meshRenderer == null) return;
            float t = (float)(System.Math.Floor(System.Math.Max(0, elapsedSeconds) * 50.0) / 50.0);
            Vector4 st = new Vector4(echelleTexture.x, echelleTexture.y,
                Mathf.Repeat(defilementTexture.x * t, 1), 1 - echelleTexture.y - Mathf.Repeat(defilementTexture.y * t, 1));
            if (imagesParSeconde > 0)
            {
                int image = Mathf.FloorToInt(Mathf.Repeat(t * imagesParSeconde, 32));
                st = new Vector4(0.125f, 0.25f, (image % 8) * 0.125f, 0.75f - (image / 8) * 0.25f);
            }

            float intensite = Mathf.Max(0, 1 + amplitudeRapide * Mathf.Sin(2 * Mathf.PI * 10 * t)
                + amplitudeLente * Mathf.Sin(2 * Mathf.PI * t));
            float alpha = 1;
            if (dureeCycle > 0)
            {
                float phase = Mathf.Repeat(decalageCycle + t, dureeCycle);
                transform.localPosition = positionDepart + vitesse * phase;
                alpha = dureeFondu > 0 ? Mathf.Clamp01(Mathf.Min(phase, dureeCycle - phase) / dureeFondu) : 1;
            }
            properties.SetVector(Map, st);
            properties.SetFloat(Intensity, intensite);
            properties.SetFloat(Alpha, alpha);
            meshRenderer.SetPropertyBlock(properties);
            if (orienterVersCamera)
            {
                Camera cam = Camera.main;
                if (cam != null && (transform.position - cam.transform.position).sqrMagnitude > 0.0001f)
                {
                    // Le bas de la flamme correspond à l’axe local +Y dans l’atlas.
                    transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, -cam.transform.up);
                }
            }
        }

        private void OnDisable()
        {
            if (meshRenderer != null) meshRenderer.SetPropertyBlock(null);
            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
        }
    }
}
