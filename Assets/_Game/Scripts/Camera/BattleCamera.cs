using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Camera), typeof(ProtectionCamera))]
[DefaultExecutionOrder(50)]
public class BattleCamera : MonoBehaviour
{
    [Header("Combattants")]
    [FormerlySerializedAs("blueFighter")]
    [SerializeField] private Transform combattantBleu;
    [FormerlySerializedAs("redFighter")]
    [SerializeField] private Transform combattantRouge;

    [Header("Points animés (facultatifs)")]
    [Tooltip("Point du corps suivi par la caméra. Sans point animé, utilise les pieds + 1,2 unité.")]
    [SerializeField] private Transform pointAnimeBleu;
    [SerializeField] private Transform pointAnimeRouge;
    [SerializeField, Min(0.1f)] private float echelleCadrageBleu = 1f;
    [SerializeField, Min(0.1f)] private float echelleCadrageRouge = 1f;

    private const float PasNatif = 1f / 50f;
    private Camera cameraVue;
    private ProtectionCamera protection;
    private CharacterController formeBleue;
    private CharacterController formeRouge;
    private readonly BattleCameraState suivi = new BattleCameraState();
    private FighterMotor moteurBleu, moteurRouge;
    private BattleManager bataille;
    private RingOutCamera sortie;
    private readonly RaycastHit[] contactsSol = new RaycastHit[16];
    private Vector3 ancrageBleu;
    private Vector3 ancrageRouge;
    private Vector3 positionPrecedente;
    private Vector3 positionCourante;
    private Vector3 ciblePrecedente;
    private Vector3 cibleCourante;
    private Quaternion rotationPrecedente;
    private Quaternion rotationCourante;
    private float tempsAccumule;
    private bool initialise;
    private int calquesSol;

    // Les plans d'occultation visent les deux points animés avant le lissage du suivi.
    internal Vector3 CibleBleue => sortie?.AncrageBleu ?? LirePointCorps(combattantBleu, formeBleue, pointAnimeBleu);
    internal Vector3 CibleRouge => sortie?.AncrageRouge ?? LirePointCorps(combattantRouge, formeRouge, pointAnimeRouge);

    private void Awake()
    {
        protection = GetComponent<ProtectionCamera>();
        if (combattantBleu == null || combattantRouge == null || protection == null || !protection.EstConfiguree)
        {
            Debug.LogError("BattleCamera : renseigner les deux combattants et la sphère de protection.", this);
            enabled = false;
            return;
        }

        cameraVue = GetComponent<Camera>();
        formeBleue = combattantBleu.GetComponent<CharacterController>();
        formeRouge = combattantRouge.GetComponent<CharacterController>();
        moteurBleu = combattantBleu.GetComponent<FighterMotor>();
        moteurRouge = combattantRouge.GetComponent<FighterMotor>();
        bataille = FindAnyObjectByType<BattleManager>();
        calquesSol = ~LayerMask.GetMask("Combattants", "LimitesArene");
    }

    private void LateUpdate() => Suivre(Time.deltaTime);

    private void Suivre(float tempsEcoule)
    {
        if (combattantBleu == null || combattantRouge == null || tempsEcoule <= 0f) return;
        if (!initialise) ReinitialiserCadrage();
        if (sortie != null && bataille != null && bataille.MatchTermine) return;

        bool bleuSort = moteurBleu != null && moteurBleu.BordFranchi;
        bool rougeSort = moteurRouge != null && moteurRouge.BordFranchi;
        if (sortie == null && (bleuSort || rougeSort))
        {
            sortie = new RingOutCamera(suivi, protection, bleuSort, bleuSort ? formeBleue : formeRouge,
                CibleBleue, CibleRouge, Mathf.Max(echelleCadrageBleu, echelleCadrageRouge));
        }
        else if (sortie != null && !bleuSort && !rougeSort)
            ReinitialiserCadrage();

        tempsAccumule += tempsEcoule;
        // La simulation caméra avance par pas fixes de 20 ms (50 Hz), y compris ses zones mortes.
        while (tempsAccumule + 0.000001f >= PasNatif)
        {
            AvancerSuivi();
            tempsAccumule = Mathf.Max(0f, tempsAccumule - PasNatif);
        }

        // Affiche un point entre les deux derniers états, à chaque image rendue.
        AppliquerCadrage(Mathf.Clamp01(tempsAccumule / PasNatif), tempsEcoule);
    }

    public void ReinitialiserCadrage()
    {
        sortie = null;
        if (cameraVue == null || combattantBleu == null || combattantRouge == null) return;
        protection.Reinitialiser(cameraVue, combattantBleu, combattantRouge, calquesSol);
        ancrageBleu = LirePointCorps(combattantBleu, formeBleue, pointAnimeBleu);
        ancrageRouge = LirePointCorps(combattantRouge, formeRouge, pointAnimeRouge);
        suivi.Reinitialiser(LireCible(true), LireCible(false));
        positionCourante = positionPrecedente = suivi.Position;
        cibleCourante = ciblePrecedente = suivi.Cible;
        rotationCourante = rotationPrecedente = Quaternion.LookRotation(suivi.Cible - positionCourante, Vector3.up);
        tempsAccumule = 0f;
        initialise = true;
        AppliquerCadrage(1f);
    }

    private void AvancerSuivi()
    {
        positionPrecedente = positionCourante;
        ciblePrecedente = cibleCourante;
        rotationPrecedente = rotationCourante;
        if (sortie != null)
            positionCourante = sortie.Avancer(suivi);
        else
        {
            ancrageBleu = FiltrerAncrage(ancrageBleu, CibleBleue);
            ancrageRouge = FiltrerAncrage(ancrageRouge, CibleRouge);
            suivi.Avancer(LireCible(true), LireCible(false));
            positionCourante = suivi.Position;
        }
        cibleCourante = suivi.Cible;
        rotationCourante = Quaternion.LookRotation(suivi.Cible - positionCourante, Vector3.up);
    }

    private static Vector3 FiltrerAncrage(Vector3 ancrage, Vector3 pointAnime)
    {
        ancrage += 0.1f * (pointAnime - ancrage);
        ancrage.y = Mathf.Max(0.8f, ancrage.y);
        return ancrage;
    }

    private BattleCameraState.CibleCombattant LireCible(bool bleu)
    {
        Transform combattant = bleu ? combattantBleu : combattantRouge;
        CharacterController forme = bleu ? formeBleue : formeRouge;
        Vector3 pieds = LirePieds(combattant, forme);
        float sol = pieds.y;
        int nombre = Physics.RaycastNonAlloc(pieds + Vector3.up * 0.5f, Vector3.down,
            contactsSol, 3f, calquesSol, QueryTriggerInteraction.Ignore);
        float meilleurSol = float.NegativeInfinity;
        for (int i = 0; i < nombre; i++)
        {
            RaycastHit contact = contactsSol[i];
            if (contact.normal.y >= 0.5f)
                meilleurSol = Mathf.Max(meilleurSol, contact.point.y);
        }
        if (!float.IsNegativeInfinity(meilleurSol)) sol = meilleurSol;
        Vector3 origineAnimee = LirePointCorps(combattant, forme, bleu ? pointAnimeBleu : pointAnimeRouge);
        float sommet = forme != null
            ? pieds.y + forme.height * Mathf.Abs(combattant.lossyScale.y) : origineAnimee.y;
        return new BattleCameraState.CibleCombattant(bleu ? ancrageBleu : ancrageRouge,
            sol, bleu ? echelleCadrageBleu : echelleCadrageRouge, origineAnimee,
            new Vector2(pieds.y, sommet));
    }

    private static Vector3 LirePieds(Transform combattant, CharacterController forme)
    {
        return forme != null
            ? combattant.TransformPoint(forme.center - Vector3.up * (forme.height * 0.5f))
            : combattant.position;
    }

    private static Vector3 LirePointCorps(Transform combattant, CharacterController forme, Transform pointAnime)
    {
        return pointAnime != null ? pointAnime.position : LirePieds(combattant, forme) + Vector3.up * 1.2f;
    }

    private void AppliquerCadrage(float interpolation, float tempsEcoule = 0f)
    {
        Vector3 position = Vector3.Lerp(positionPrecedente, positionCourante, interpolation);
        Vector3 cible = Vector3.Lerp(ciblePrecedente, cibleCourante, interpolation);
        // Applique la protection contre le décor après interpolation, sans altérer le suivi 50 Hz.
        Vector3 piedsBleus = LirePieds(combattantBleu, formeBleue);
        Vector3 piedsRouges = LirePieds(combattantRouge, formeRouge);
        Vector3 positionProtegee = protection.CorrigerPosition(cible, position, piedsBleus, piedsRouges, tempsEcoule, sortie);
        Quaternion rotation = Quaternion.Slerp(rotationPrecedente, rotationCourante, interpolation);
        if ((positionProtegee - position).sqrMagnitude > 0.0000001f &&
            (cible - positionProtegee).sqrMagnitude > 0.0001f)
            rotation = Quaternion.LookRotation(cible - positionProtegee, Vector3.up);
        transform.SetPositionAndRotation(positionProtegee, rotation);
    }

    private void OnDisable() => initialise = false;
}
