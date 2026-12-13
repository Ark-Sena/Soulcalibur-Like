using UnityEngine;

// Les parois restent solides pour les joueurs. Seul leur rendu change devant la caméra.
[DefaultExecutionOrder(100), DisallowMultipleComponent]
public sealed class ParoisCamera : MonoBehaviour
{
    [System.Serializable]
    private class Groupe
    {
        public int[] indicesPlans;
        public int[] plansExclusion = System.Array.Empty<int>();
        [Tooltip("Normale locale du fondu angulaire de la cage. Zéro désactive ce fondu.")]
        public Vector3 normaleFondu = Vector3.zero;
        public Renderer[] parois;
        public Renderer[] doublures;
        [System.NonSerialized] public byte historique;
        [System.NonSerialized] public float cible = -1f;
        public float Opacite => Mathf.Lerp(historique / 255f, cible, 0.05f);
    }

    [SerializeField, Min(0f)] private float margeCadrage = 0.05f;
    [SerializeField] private Matrix4x4[] plans = System.Array.Empty<Matrix4x4>();
    [SerializeField] private Groupe[] groupes = System.Array.Empty<Groupe>();

    internal float MargeCadrage => margeCadrage;

    private static readonly int OpaciteParoi = Shader.PropertyToID("_OpaciteParoi");
    private static readonly int OpaciteDoublure = Shader.PropertyToID("_EffectAlpha");
    private MaterialPropertyBlock proprietes;
    private BattleCamera vue;
    private float[] masques;

    private void Start()
    {
        proprietes = new MaterialPropertyBlock();
        Camera cameraPrincipale = Camera.main;
        if (cameraPrincipale != null) vue = cameraPrincipale.GetComponent<BattleCamera>();
        masques = new float[plans.Length];
    }

    private void FixedUpdate()
    {
        // Hors occultation, le jeu conserve l'octet pour la prochaine apparition.
        foreach (Groupe groupe in groupes)
            if (groupe.cible >= 0f)
                groupe.historique = (byte)(groupe.Opacite * 255f);
    }

    private void LateUpdate()
    {
        if (vue == null) return;
        Vector3 oeil = transform.InverseTransformPoint(vue.transform.position);
        Vector3 avant = transform.InverseTransformDirection(vue.transform.forward);
        Vector3 bleu = transform.InverseTransformPoint(vue.CibleBleue);
        Vector3 rouge = transform.InverseTransformPoint(vue.CibleRouge);
        for (int i = 0; i < plans.Length; i++)
            masques[i] = CalculerMasque(plans[i], oeil, bleu, rouge);

        foreach (Groupe groupe in groupes)
        {
            if (groupe == null) continue;
            float masque = -1f;
            if (groupe.indicesPlans != null)
            {
                foreach (int i in groupe.indicesPlans)
                    if (i >= 0 && i < masques.Length) masque = Mathf.Max(masque, masques[i]);
            }
            // À Ostrheinsburg, le panneau bas adjacent disparaît derrière les piliers.
            if (groupe.plansExclusion != null)
            {
                foreach (int i in groupe.plansExclusion)
                    if (i >= 0 && i < masques.Length && masques[i] >= 0f) masque = -1f;
            }

            // Le plan masque la paroi dès zéro, avant tout fondu angulaire.
            float alpha = masque >= 0f ? 0f : OpaciteSelonVue(avant, groupe.normaleFondu);
            if (groupe.parois != null)
            {
                foreach (Renderer paroi in groupe.parois)
                {
                    if (paroi == null) continue;
                    paroi.forceRenderingOff = alpha <= 0f;
                    if (alpha > 0f && groupe.normaleFondu != Vector3.zero)
                        ReglerOpacite(paroi, OpaciteParoi, alpha);
                }
            }

            // Les doublures pleines des piliers apparaissent même pour un masque nul.
            groupe.cible = masque;
            if (groupe.doublures != null)
            {
                float opaciteDoublure = groupe.Opacite;
                foreach (Renderer bas in groupe.doublures)
                {
                    if (bas == null) continue;
                    bas.forceRenderingOff = masque < 0f;
                    if (bas.forceRenderingOff) continue;
                    if (bas.sharedMaterial == null ||
                        bas.sharedMaterial.renderQueue <= (int)UnityEngine.Rendering.RenderQueue.GeometryLast) continue;
                    bas.forceRenderingOff = opaciteDoublure <= 0f;
                    if (!bas.forceRenderingOff) ReglerOpacite(bas, OpaciteDoublure, opaciteDoublure);
                }
            }
        }
    }

    private void ReglerOpacite(Renderer cible, int propriete, float valeur)
    {
        cible.GetPropertyBlock(proprietes);
        proprietes.SetFloat(propriete, valeur);
        cible.SetPropertyBlock(proprietes);
    }

    private static float OpaciteSelonVue(Vector3 avant, Vector3 normale)
    {
        // Fondu progressif des barreaux entre 70° (cos ≈ 0,342) et 71° (cos ≈ 0,326) face à la caméra.
        return Mathf.InverseLerp(0.34202015f, 0.32556817f, Vector3.Dot(avant, normale));
    }

    private static float CalculerMasque(Matrix4x4 plan, Vector3 oeil, Vector3 bleu, Vector3 rouge)
    {
        Vector3 origine = plan.MultiplyPoint3x4(oeil);
        if (origine.y > 0f) return -1f;
        if (Traverse(origine, plan.MultiplyPoint3x4(bleu)) || Traverse(origine, plan.MultiplyPoint3x4(rouge)))
            return Mathf.Clamp01(-2f * origine.y - 1f);
        return -1f;
    }

    // Dans le repère local du plan d'occultation, le panneau est un carré de côté 1 à Y = 0.
    private static bool Traverse(Vector3 oeil, Vector3 cible)
    {
        if (cible.y <= oeil.y) return false;
        if (cible.y < 0f && !DansPanneau(cible)) return false;
        Vector3 intersection = cible - (cible - oeil) * (Mathf.Abs(cible.y) / (cible.y - oeil.y));
        return DansPanneau(intersection);
    }

    private static bool DansPanneau(Vector3 point) =>
        Mathf.Abs(point.x) <= 0.5f && Mathf.Abs(point.z) <= 0.5f;

    private void OnDisable()
    {
        foreach (Groupe groupe in groupes)
        {
            foreach (Renderer paroi in groupe.parois)
            {
                if (paroi == null) continue;
                paroi.forceRenderingOff = false;
                if (groupe.normaleFondu != Vector3.zero) paroi.SetPropertyBlock(null);
            }
            foreach (Renderer bas in groupe.doublures)
            {
                if (bas == null) continue;
                bas.forceRenderingOff = false;
                bas.SetPropertyBlock(null);
            }
            groupe.historique = 0;
            groupe.cible = -1f;
        }
    }
}
