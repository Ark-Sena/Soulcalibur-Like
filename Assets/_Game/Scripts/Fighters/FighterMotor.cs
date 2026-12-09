using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class FighterMotor : MonoBehaviour
{
    // Sur le sol de Kaminoi, l'impulsion horizontale conserve cette fraction à chaque tick PAL (50 Hz).
    private const float AmortissementRecul = 0.8545f;
    private const float AmortissementInertiePoussee = 0.9f;
    private const float FrequencePal = 50f;
    private const float VitessePlaquageSol = -2f;
    private const float VitesseChuteMaximale = -50f;

    [Header("Bords franchissables lors d'un recul")]
    [SerializeField] private LayerMask limitesFranchissables;
    [SerializeField, Min(0f)] private float dureeFranchissement = 0.75f;

    private CharacterController controleur;
    private FighterRingOut sortieRing;
    private float vitesseVerticale;
    private int exclusionsInitiales;
    private bool franchissementEnCours;
    private float finFranchissement;

    // Recul d'impact ou de blocage (courbe analytique interpolée entre ticks PAL).
    private Vector3 trajetRecul;
    private double debutRecul;
    private float progressionRecul;

    // Glissade résiduelle après une poussée au corps à corps.
    private Vector3 pasInertie;
    private double dernierTickPoussee;

    private void Awake()
    {
        controleur = GetComponent<CharacterController>();
        exclusionsInitiales = controleur.excludeLayers;
        sortieRing = GetComponent<FighterRingOut>();
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return;

        AvancerRecul();
        AppliquerGravite();

        if (franchissementEnCours && Time.time >= finFranchissement && controleur.isGrounded)
            RestaurerLimites();
    }

    // Exécuté après FighterMovement.Update() pour ne freiner la poussée qu'une fois le contact rompu.
    private void LateUpdate() => AvancerInertiePoussee();

    public void Deplacer(Vector3 deplacement)
    {
        if (controleur != null && controleur.enabled && gameObject.activeInHierarchy)
            controleur.Move(deplacement);
    }

    public void PousserAuSol(Vector3 deplacement)
    {
        if (!controleur.isGrounded || franchissementEnCours || trajetRecul != Vector3.zero) return;
        if (sortieRing != null && sortieRing.EstSortiDuRing) return;

        Vector3 avant = transform.position;
        Deplacer(deplacement);
        pasInertie = transform.position - avant;
        pasInertie.y = 0f;
        dernierTickPoussee = Time.fixedTimeAsDouble;
    }

    public void Replacer(Vector3 position, Quaternion rotation)
    {
        // Une remise en place de round ne doit pas balayer le trajet jusqu'au départ.
        if (controleur == null) controleur = GetComponent<CharacterController>();
        bool etaitActif = controleur.enabled;
        controleur.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        if (TryGetComponent(out FighterAttackZone zone)) zone.OublierPose();
        vitesseVerticale = 0f;
        ArreterRecul();
        controleur.enabled = etaitActif;
    }

    public void Reculer(Vector3 deplacement, bool autoriseEjection = false)
    {
        ArreterRecul();
        deplacement.y = 0f;
        if (deplacement.sqrMagnitude < 0.00000001f) return;

        trajetRecul = deplacement;
        debutRecul = Time.timeAsDouble;
        progressionRecul = 0f;

        // Seul un coup autorisé peut franchir les bords du ring ; les murs restent solides.
        if (autoriseEjection)
        {
            franchissementEnCours = true;
            finFranchissement = Time.time + dureeFranchissement;
            controleur.excludeLayers = exclusionsInitiales | limitesFranchissables.value;
        }
    }

    public void OrienterVers(Vector3 cible, float angleMaximal = 180f, float proportion = 1f)
    {
        Vector3 direction = cible - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.000001f) return;

        Quaternion orientation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), proportion);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, orientation, angleMaximal);
    }

    public void ArreterRecul()
    {
        trajetRecul = Vector3.zero;
        pasInertie = Vector3.zero;
        RestaurerLimites();
    }

    private void AppliquerGravite()
    {
        // Reste au contact du sol, même lorsque les commandes sont désactivées.
        vitesseVerticale = controleur.isGrounded && vitesseVerticale < 0f
            ? VitessePlaquageSol
            : Mathf.Max(vitesseVerticale + Physics.gravity.y * Time.deltaTime, VitesseChuteMaximale);
        Deplacer(Vector3.up * (vitesseVerticale * Time.deltaTime));
    }

    private void AvancerRecul()
    {
        if (trajetRecul == Vector3.zero) return;

        float ticks = (float)((Time.timeAsDouble - debutRecul) * FrequencePal);
        int tick = Mathf.FloorToInt(ticks);
        // Somme des impulsions à 50 Hz, interpolée entre deux positions de simulation.
        float restant = Mathf.Pow(AmortissementRecul, tick) * Mathf.Lerp(1f, AmortissementRecul, ticks - tick);
        float progression = restant < 0.0001f ? 1f : 1f - restant;

        Deplacer(trajetRecul * (progression - progressionRecul));
        progressionRecul = progression;

        if (progression >= 1f || (sortieRing != null && sortieRing.EstSortiDuRing))
            trajetRecul = Vector3.zero;
    }

    private void AvancerInertiePoussee()
    {
        if (pasInertie == Vector3.zero) return;

        int ticks = Mathf.RoundToInt((float)((Time.fixedTimeAsDouble - dernierTickPoussee) / Time.fixedDeltaTime));
        for (int i = 0; i < ticks; i++)
        {
            pasInertie *= AmortissementInertiePoussee;
            if (pasInertie.sqrMagnitude < 0.000001f)
            {
                pasInertie = Vector3.zero;
                break;
            }
            Deplacer(pasInertie);
        }
        dernierTickPoussee = Time.fixedTimeAsDouble;
    }

    private void RestaurerLimites()
    {
        franchissementEnCours = false;
        if (controleur != null) controleur.excludeLayers = exclusionsInitiales;
    }

    private void OnDisable() => ArreterRecul();
}