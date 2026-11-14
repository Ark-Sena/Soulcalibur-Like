using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter))]
public class RingArena : MonoBehaviour
{
    [SerializeField, Min(2f)] private float tailleCote = 12f;
    [Tooltip("Marge provisoire pour garder les capsules sur le sol lors des déplacements et reculs ordinaires.")]
    [SerializeField, Min(0f)] private float margeInterieure = 0.5f;
    [SerializeField] private bool ringOutActifs = true;
    [SerializeField] private bool afficherGizmos = true;

    public bool RingOutActifs => isActiveAndEnabled && ringOutActifs;
    public float HauteurSol => transform.position.y;
    public float TailleCote => Mathf.Max(2f, tailleCote);

    private void OnEnable() => ActualiserSol();
    private void Update() => ActualiserSol();

    public bool Contient(Vector3 position)
    {
        Vector3 locale = Quaternion.Inverse(transform.rotation) * (position - transform.position);
        float demiCote = TailleCote * 0.5f;
        return Mathf.Abs(locale.x) <= demiCote && Mathf.Abs(locale.z) <= demiCote;
    }

    public Vector3 LimiterPosition(Vector3 position)
    {
        Vector3 locale = Quaternion.Inverse(transform.rotation) * (position - transform.position);
        float limite = Mathf.Max(0f, TailleCote * 0.5f - Mathf.Max(0f, margeInterieure));
        locale.x = Mathf.Clamp(locale.x, -limite, limite);
        locale.z = Mathf.Clamp(locale.z, -limite, limite);
        Vector3 resultat = transform.position + transform.rotation * locale;
        resultat.y = position.y;
        return resultat;
    }

    private void ActualiserSol()
    {
        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if (mesh == null || mesh.bounds.size.x <= 0f || mesh.bounds.size.z <= 0f) return;
        Vector3 echelle = transform.localScale;
        echelle.x = TailleCote / mesh.bounds.size.x;
        echelle.z = TailleCote / mesh.bounds.size.z;
        if (transform.localScale != echelle) transform.localScale = echelle;
    }

    private void OnDrawGizmos()
    {
        if (!afficherGizmos || !enabled) return;
        Matrix4x4 matriceInitiale = Gizmos.matrix;
        Color couleurInitiale = Gizmos.color;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.color = ringOutActifs ? Color.yellow : Color.gray;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(TailleCote, 0.02f, TailleCote));
        float coteInterieur = Mathf.Max(0f, TailleCote - 2f * Mathf.Max(0f, margeInterieure));
        Gizmos.color = new Color(0.4f, 1f, 0.4f);
        Gizmos.DrawWireCube(Vector3.up * 0.02f, new Vector3(coteInterieur, 0.02f, coteInterieur));
        Gizmos.matrix = matriceInitiale;
        Gizmos.color = couleurInitiale;
    }
}
