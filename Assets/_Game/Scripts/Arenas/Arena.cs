using UnityEngine;

[DisallowMultipleComponent]
public sealed class Arena : MonoBehaviour
{
    [Tooltip("Nom conservé pour la présentation de l'arène avant le combat.")]
    [SerializeField] private string nomArene;
    [SerializeField] private Transform departBleu;
    [SerializeField] private Transform departRouge;
    [Header("Ambiance")]
    [SerializeField] private Color lumiereAmbiante = Color.gray;
    [Tooltip("Lumière directionnelle utilisée pour éclairer les combattants et projeter leur ombre.")]
    [SerializeField] private Light lumierePrincipale;
    [SerializeField] private Material materiauCiel;
    [Header("Sortie d'arène")]
    [SerializeField] private float hauteurChute = -0.5f;
    [Tooltip("Rectangle local X/Z : Y correspond à Z. Une zone vide désactive cette détection.")]
    [SerializeField] private Rect zoneChuteXZ;

    public string NomArene => nomArene;
    public Transform DepartBleu => departBleu;
    public Transform DepartRouge => departRouge;

    public void AppliquerAmbiance()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = lumiereAmbiante;
        RenderSettings.skybox = materiauCiel;
        if (lumierePrincipale != null)
            RenderSettings.sun = lumierePrincipale;
    }

    public bool DetecterChute(Vector3 pointDeTest)
    {
        if (zoneChuteXZ.width <= 0f || zoneChuteXZ.height <= 0f) return false;
        Vector3 point = transform.InverseTransformPoint(pointDeTest);
        return point.y < hauteurChute &&
            point.x >= zoneChuteXZ.xMin && point.x <= zoneChuteXZ.xMax &&
            point.z >= zoneChuteXZ.yMin && point.z <= zoneChuteXZ.yMax;
    }
}
