using UnityEngine;

// Génère la traînée lumineuse du katana en LateUpdate (après l'interpolation 50 Hz de MitsurugiNativeRig).
[DefaultExecutionOrder(20)]
[DisallowMultipleComponent]
[RequireComponent(typeof(FighterCombat))]
public sealed class FighterWeaponTrail : MonoBehaviour
{
    private const int CapacitePoints = 32;

    [Header("Références")]
    [SerializeField] private Transform osLame;
    [SerializeField] private Material materiauTrainee;
    [Tooltip("Extrémités locales du tranchant mesurées sur l'os du katana.")]
    [SerializeField] private Vector3 baseLocale = new Vector3(0f, 0.10f, 0.025f);
    [SerializeField] private Vector3 pointeLocale = new Vector3(0f, 0.92f, -0.08f);

    [Header("Rendu SCII (GX Color0 + échelle TEV x2)")]
    [SerializeField, Min(0.04f)] private float dureePersistance = 0.14f;
    [SerializeField, Min(0.005f)] private float distanceMinEchantillon = 0.025f;
    // Couleur GX relevée sur A et B de Mitsurugi : RGB (102, 31, 31) avec échelle TEV x2 et alpha ~153/255.
    [SerializeField] private Color couleurStandard = new Color(102f / 255f, 31f / 255f, 31f / 255f, 0.65f);
    [SerializeField] private Color couleurImparable = new Color(1f, 0.38f, 0.10f, 0.85f);

    private struct Echantillon
    {
        public Vector3 baseMonde;
        public Vector3 pointeMonde;
        public float instant;
        public Color couleur;
    }

    private FighterCombat combat;
    private FighterReaction reaction;
    private GameObject objetRuban;
    private Mesh maillage;
    private MeshRenderer rendu;

    private readonly Echantillon[] echantillons = new Echantillon[CapacitePoints];
    private readonly Vector3[] sommets = new Vector3[CapacitePoints * 2];
    private readonly Vector2[] uvs = new Vector2[CapacitePoints * 2];
    private readonly Color[] couleurs = new Color[CapacitePoints * 2];
    private readonly int[] triangles = new int[(CapacitePoints - 1) * 6];
    private int nombreEchantillons;
    private uint derniereAttaque;

    private void Awake()
    {
        combat = GetComponent<FighterCombat>();
        reaction = GetComponent<FighterReaction>();

        if (osLame == null)
            osLame = TrouverOsLame();

        CreerObjetRuban();
    }

    private void CreerObjetRuban()
    {
        objetRuban = new GameObject($"{name}_TraineeKatana");
        objetRuban.hideFlags = HideFlags.DontSave;
        MeshFilter filtre = objetRuban.AddComponent<MeshFilter>();
        rendu = objetRuban.AddComponent<MeshRenderer>();
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        rendu.sharedMaterial = materiauTrainee;

        maillage = new Mesh { name = "TraineeKatana" };
        maillage.MarkDynamic();
        filtre.sharedMesh = maillage;
    }

    private Transform TrouverOsLame()
    {
        foreach (Transform enfant in GetComponentsInChildren<Transform>(true))
        {
            if (enfant.name.Contains("katana", System.StringComparison.OrdinalIgnoreCase) ||
                enfant.name.Contains("B_WEP", System.StringComparison.OrdinalIgnoreCase) ||
                enfant.name.Contains("Wep", System.StringComparison.OrdinalIgnoreCase))
                return enfant;
        }
        return null;
    }

    private void OnDisable()
    {
        ViderRuban();
        if (rendu != null) rendu.enabled = false;
    }

    private void OnDestroy()
    {
        if (maillage != null) Destroy(maillage);
        if (objetRuban != null) Destroy(objetRuban);
    }

    private void LateUpdate()
    {
        if (osLame == null || materiauTrainee == null || maillage == null) return;
        if (Time.timeScale <= 0f) return;

        float maintenant = Time.time;
        PurgerAnciensEchantillons(maintenant);

        if (EstEmissionActive(out bool imparable))
        {
            if (combat.NumeroAttaque != derniereAttaque)
            {
                derniereAttaque = combat.NumeroAttaque;
                ViderRuban();
            }

            Vector3 pBase = osLame.TransformPoint(baseLocale);
            Vector3 pPointe = osLame.TransformPoint(pointeLocale);
            if (nombreEchantillons == 0 ||
                (pPointe - echantillons[nombreEchantillons - 1].pointeMonde).sqrMagnitude >= distanceMinEchantillon * distanceMinEchantillon)
            {
                AjouterEchantillon(pBase, pPointe, maintenant, imparable ? couleurImparable : couleurStandard);
            }
        }

        ReconstruireMaillage(maintenant);
    }

    private bool EstEmissionActive(out bool imparable)
    {
        imparable = false;
        if (combat == null || !combat.AttaqueEnCours) return false;
        if (reaction != null && (reaction.HitstunActif || reaction.EnChute)) return false;

        CombatAction action = combat.DeuxiemeHorizontale ? CombatAction.HorizontaleSuite : combat.AttaqueActuelle;
        FighterAttackProfile.Attaque donnees = combat.LireAttaque(action);
        bool utiliseLame = (donnees.zones & (GroupeFrappe.Lame | GroupeFrappe.TraversDeLame)) != 0;
        if (!utiliseLame) return false;

        imparable = donnees.imparable;
        // Affiche le ruban dès la fin du démarrage jusqu'à la fin de la fenêtre active (+2 ticks visuels).
        int debutVisuel = Mathf.Max(1, Mathf.RoundToInt(donnees.startup / Time.fixedDeltaTime) - 2);
        int finVisuelle = Mathf.RoundToInt((donnees.startup + donnees.active) / Time.fixedDeltaTime) + 2;
        return combat.TickAttaque >= debutVisuel && combat.TickAttaque <= finVisuelle;
    }

    private void PurgerAnciensEchantillons(float maintenant)
    {
        int premierValide = 0;
        while (premierValide < nombreEchantillons &&
            maintenant - echantillons[premierValide].instant > dureePersistance)
        {
            premierValide++;
        }

        if (premierValide == 0) return;

        int restants = nombreEchantillons - premierValide;
        for (int i = 0; i < restants; i++)
            echantillons[i] = echantillons[premierValide + i];
        nombreEchantillons = restants;
    }

    private void AjouterEchantillon(Vector3 baseMonde, Vector3 pointeMonde, float instant, Color couleur)
    {
        if (nombreEchantillons >= CapacitePoints)
        {
            for (int i = 1; i < CapacitePoints; i++)
                echantillons[i - 1] = echantillons[i];
            nombreEchantillons = CapacitePoints - 1;
        }

        echantillons[nombreEchantillons++] = new Echantillon
        {
            baseMonde = baseMonde,
            pointeMonde = pointeMonde,
            instant = instant,
            couleur = couleur
        };
    }

    private void ReconstruireMaillage(float maintenant)
    {
        if (nombreEchantillons < 2)
        {
            if (rendu != null) rendu.enabled = false;
            return;
        }

        rendu.enabled = true;
        int nbSommets = nombreEchantillons * 2;

        for (int i = 0; i < nombreEchantillons; i++)
        {
            Echantillon e = echantillons[i];
            float ageNormalise = Mathf.Clamp01((maintenant - e.instant) / dureePersistance);
            float fondu = 1f - ageNormalise;
            fondu *= fondu;

            // Échantillonne la moitié inférieure lisse de T012 en évitant la fente verticale supérieure.
            float angle = Mathf.Lerp(0.18f * Mathf.PI, 0.82f * Mathf.PI, 1f - ageNormalise);
            Vector2 uvBase = new Vector2(0.5f + Mathf.Cos(angle) * 0.18f, 0.42f - Mathf.Sin(angle) * 0.18f);
            Vector2 uvPointe = new Vector2(0.5f + Mathf.Cos(angle) * 0.46f, 0.42f - Mathf.Sin(angle) * 0.46f);

            int idx = i * 2;
            sommets[idx] = e.baseMonde;
            sommets[idx + 1] = e.pointeMonde;
            uvs[idx] = uvBase;
            uvs[idx + 1] = uvPointe;

            Color cBase = e.couleur;
            cBase.a *= fondu * 0.28f;
            Color cPointe = e.couleur;
            cPointe.a *= fondu;
            couleurs[idx] = cBase;
            couleurs[idx + 1] = cPointe;
        }

        int nbTriangles = (nombreEchantillons - 1) * 6;
        for (int i = 0; i < nombreEchantillons - 1; i++)
        {
            int v = i * 2;
            int t = i * 6;
            triangles[t] = v;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = v + 2;
            triangles[t + 3] = v + 2;
            triangles[t + 4] = v + 1;
            triangles[t + 5] = v + 3;
        }

        maillage.Clear();
        maillage.SetVertices(sommets, 0, nbSommets);
        maillage.SetUVs(0, uvs, 0, nbSommets);
        maillage.SetColors(couleurs, 0, nbSommets);
        maillage.SetTriangles(triangles, 0, nbTriangles, 0);
        maillage.RecalculateBounds();
    }

    private void ViderRuban()
    {
        nombreEchantillons = 0;
        if (maillage != null) maillage.Clear();
    }
}
