using System;
using System.Collections;
using UnityEngine;

[Flags]
public enum GroupeFrappe
{
    Aucun = 0,
    Tete = 1 << 0,
    Buste = 1 << 2,
    Bassin = 1 << 3,
    MainDroite = 1 << 4,
    MainGauche = 1 << 5,
    PiedDroit = 1 << 6,
    PiedGauche = 1 << 7,
    EpauleDroite = 1 << 8,
    EpauleGauche = 1 << 9,
    AvantBrasDroit = 1 << 10,
    AvantBrasGauche = 1 << 11,
    CuisseDroite = 1 << 12,
    CuisseGauche = 1 << 13,
    GenouDroit = 1 << 14,
    GenouGauche = 1 << 15,
    TibiaDroit = 1 << 17,
    TibiaGauche = 1 << 18,
    Lame = 1 << 20,
    TraversDeLame = 1 << 21
}

[DisallowMultipleComponent]
public sealed class FighterAttackZone : MonoBehaviour
{
    [Serializable]
    private struct Forme
    {
        public GroupeFrappe groupe;
        public Transform os;
        public Vector3 debut, fin;
        [Tooltip("Rayon des sphères du corps. Un segment a un rayon nul.")]
        public float rayon;
    }

    private struct PoseForme
    {
        public Vector3 debut, fin;
        public float rayon;
    }

    [SerializeField] private Forme[] formes = Array.Empty<Forme>();
    private PoseForme[] precedente, courante;
    private double dernierTick;
    private static readonly WaitForFixedUpdate ApresAnimator = new();

    public event Action PoseEvaluee;

    // Position affichée, indépendante des poses fixes utilisées pour les impacts.
    internal Vector3 ExtremiteAffichee
    {
        get
        {
            foreach (Forme forme in formes)
                if (forme.groupe == GroupeFrappe.Lame && forme.os != null)
                    return forme.os.TransformPoint(forme.fin);
            return transform.position;
        }
    }

    private void OnEnable()
    {
        precedente = new PoseForme[formes.Length];
        courante = new PoseForme[formes.Length];
        OublierPose();
        StartCoroutine(SuivreAnimator());
    }

    private void OnDisable() => StopAllCoroutines();

    public void OublierPose() => dernierTick = double.NegativeInfinity;

    // Échantillonne les os juste après la mise à jour de l'Animator à 50 Hz.
    private IEnumerator SuivreAnimator()
    {
        while (true)
        {
            yield return ApresAnimator;
            LirePoseFixe();
            PoseEvaluee?.Invoke();
        }
    }

    private void LirePoseFixe()
    {
        if (dernierTick == Time.fixedTimeAsDouble) return;

        (courante, precedente) = (precedente, courante);
        for (int i = 0; i < formes.Length; i++)
        {
            Forme f = formes[i];
            if (f.os == null)
            {
                courante[i] = default;
                continue;
            }

            Vector3 debutMonde = f.os.TransformPoint(f.debut);
            courante[i].debut = debutMonde;
            courante[i].fin = f.rayon > 0f ? debutMonde : f.os.TransformPoint(f.fin);
            courante[i].rayon = f.rayon * Mathf.Abs(f.os.lossyScale.x);
        }

        if (double.IsNegativeInfinity(dernierTick))
            Array.Copy(courante, precedente, formes.Length);

        dernierTick = Time.fixedTimeAsDouble;
    }

    // Après l'Animator, les deux adversaires doivent fournir la pose du même tick.
    public bool Touche(FighterAttackZone cible, GroupeFrappe groupes)
    {
        if (cible == null || !cible.isActiveAndEnabled || groupes == GroupeFrappe.Aucun) return false;

        cible.LirePoseFixe();
        for (int i = 0; i < formes.Length; i++)
        {
            if (formes[i].os == null || (formes[i].groupe & groupes) == 0) continue;
            if (FormeToucheCorps(precedente[i], courante[i], cible.courante))
                return true;
        }
        return false;
    }

    private static bool FormeToucheCorps(PoseForme avant, PoseForme apres, PoseForme[] corpsCible)
    {
        foreach (PoseForme corps in corpsCible)
        {
            if (corps.rayon <= 0f) continue;

            bool contact = apres.rayon > 0f
                ? BalayageFrappe.ProcheDuSegment(corps.debut, avant.debut, apres.debut, apres.rayon + corps.rayon)
                : BalayageFrappe.ToucheSphere(avant.debut, avant.fin, apres.debut, apres.fin, corps.debut, corps.rayon);

            if (contact) return true;
        }
        return false;
    }

    public void Dessiner(GroupeFrappe groupes)
    {
        foreach (Forme f in formes)
        {
            if (f.os == null || (f.groupe & groupes) == 0) continue;
            Vector3 debut = f.os.TransformPoint(f.debut);
            if (f.rayon > 0f) Gizmos.DrawWireSphere(debut, f.rayon * Mathf.Abs(f.os.lossyScale.x));
            else Gizmos.DrawLine(debut, f.os.TransformPoint(f.fin));
        }
    }
}
