using UnityEngine;

[DisallowMultipleComponent]
public sealed class Arena : MonoBehaviour
{
    [System.Serializable]
    private struct TriangleChute
    {
        [SerializeField] private Vector2 a;
        [SerializeField] private Vector2 b;
        [SerializeField] private Vector2 c;

        public bool Contient(Vector2 point)
        {
            // Le point doit se trouver du même côté des trois arêtes, bords compris.
            double ab = Cote(a, b, point);
            double bc = Cote(b, c, point);
            double ca = Cote(c, a, point);
            if (ab == 0 && bc == 0 && ca == 0) return false;
            return (ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0);
        }

        private static double Cote(Vector2 debut, Vector2 fin, Vector2 point)
        {
            return ((double)debut.x - point.x) * ((double)fin.y - point.y)
                 - ((double)debut.y - point.y) * ((double)fin.x - point.x);
        }
    }

    [Tooltip("Nom conservé pour la présentation de l'arène avant le combat.")]
    [SerializeField] private string nomArene;
    [SerializeField] private Transform departBleu;
    [SerializeField] private Transform departRouge;
    [Header("Ambiance")]
    [SerializeField] private Color lumiereAmbiante = Color.gray;
    [Tooltip("Lumière directionnelle utilisée pour éclairer les combattants et projeter leur ombre.")]
    [SerializeField] private Light lumierePrincipale;
    [SerializeField] private Material materiauCiel;
    [Tooltip("Fond visible au-delà du panorama. Un alpha nul conserve la couleur de la caméra.")]
    [SerializeField] private Color couleurHorizon = Color.clear;
    [Tooltip("Piste de combat et bornes de boucle en échantillons. Sans clip, le thème de Kaminoi prend le relais.")]
    [SerializeField] private BanqueAudioCombat.MusiqueBoucle musique;
    [Header("Sortie d'arène")]
    [SerializeField] private float hauteurChute = -0.5f;
    [Tooltip("Rectangle local X/Z : Y correspond à Z. Une zone vide désactive cette détection.")]
    [SerializeField] private Rect zoneChuteXZ;
    [Tooltip("Triangles locaux X/Z du plan de chute C0. Si la liste est vide, tout le rectangle compte.")]
    [SerializeField] private TriangleChute[] trianglesChuteXZ = System.Array.Empty<TriangleChute>();

    public string NomArene => nomArene;
    public Transform DepartBleu => departBleu;
    public Transform DepartRouge => departRouge;
    public BanqueAudioCombat.MusiqueBoucle Musique => musique;

    public void AppliquerAmbiance()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = lumiereAmbiante;
        RenderSettings.skybox = materiauCiel;
        if (couleurHorizon.a > 0f && Camera.main != null)
            Camera.main.backgroundColor = couleurHorizon;
        if (lumierePrincipale != null)
            RenderSettings.sun = lumierePrincipale;
    }

    public bool DetecterChute(Vector3 pointDeTest, bool sousLimiteSecours = false)
    {
        if (zoneChuteXZ.width <= 0f || zoneChuteXZ.height <= 0f) return false;
        // Le filet de sécurité des rectangles ne doit pas remplir les trous d'un plan C0.
        if (sousLimiteSecours && trianglesChuteXZ.Length == 0) return true;
        Vector3 point = transform.InverseTransformPoint(pointDeTest);
        if (point.y >= hauteurChute ||
            point.x < zoneChuteXZ.xMin || point.x > zoneChuteXZ.xMax ||
            point.z < zoneChuteXZ.yMin || point.z > zoneChuteXZ.yMax) return false;

        if (trianglesChuteXZ.Length == 0) return true;
        Vector2 positionXZ = new Vector2(point.x, point.z);
        foreach (TriangleChute triangle in trianglesChuteXZ)
        {
            if (triangle.Contient(positionXZ)) return true;
        }
        return false;
    }
}
