using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class FighterMotor : MonoBehaviour
{
    // Sur le sol de Kaminoi, l'impulsion horizontale conserve cette fraction à chaque tick PAL.
    private const float AmortissementRecul = 0.8544921875f;
    private const float FrequenceRecul = 50f;
    [Header("Bords franchissables lors d'un recul")]
    [SerializeField] private LayerMask limitesFranchissables;
    [SerializeField, Min(0f)] private float dureeFranchissement = 0.75f;

    private CharacterController controleur;
    private float vitesseVerticale;
    private int exclusionsInitiales;
    private bool franchissementEnCours;
    private float finFranchissement;
    private FighterRingOut sortieRing;
    private Vector3 trajetRecul;
    private double debutRecul;
    private float progressionRecul;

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
        // Reste au contact du sol, même lorsque les commandes sont désactivées.
        vitesseVerticale = controleur.isGrounded && vitesseVerticale < 0f
            ? -2f
            : Mathf.Max(vitesseVerticale + Physics.gravity.y * Time.deltaTime, -50f);
        Deplacer(Vector3.up * (vitesseVerticale * Time.deltaTime));
        if (franchissementEnCours && Time.time >= finFranchissement && controleur.isGrounded)
            RestaurerLimites();
    }

    public void Deplacer(Vector3 deplacement)
    {
        if (controleur != null && controleur.enabled && gameObject.activeInHierarchy)
            controleur.Move(deplacement);
    }

    public void Replacer(Vector3 position, Quaternion rotation)
    {
        // Une remise en place de round ne doit pas balayer le trajet jusqu'au départ.
        if (controleur == null) controleur = GetComponent<CharacterController>();
        bool etaitActif = controleur.enabled;
        controleur.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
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
        // Seul un coup autorisé peut franchir les bords C/D ; les murs restent solides.
        if (autoriseEjection)
        {
            franchissementEnCours = true;
            finFranchissement = Time.time + dureeFranchissement;
            controleur.excludeLayers = exclusionsInitiales | limitesFranchissables.value;
        }
    }

    private void AvancerRecul()
    {
        if (trajetRecul == Vector3.zero) return;
        float ticks = (float)((Time.timeAsDouble - debutRecul) * FrequenceRecul);
        int tick = Mathf.FloorToInt(ticks);
        // Somme des impulsions à 50 Hz, interpolée entre deux positions de simulation.
        float restant = Mathf.Pow(AmortissementRecul, tick) * Mathf.Lerp(1f, AmortissementRecul, ticks - tick);
        float progression = restant < 0.0001f ? 1f : 1f - restant;
        Deplacer(trajetRecul * (progression - progressionRecul));
        progressionRecul = progression;
        if (progression >= 1f || (sortieRing != null && sortieRing.EstSortiDuRing))
            trajetRecul = Vector3.zero;
    }

    public void ArreterRecul()
    {
        trajetRecul = Vector3.zero;
        RestaurerLimites();
    }

    private void RestaurerLimites()
    {
        franchissementEnCours = false;
        if (controleur != null) controleur.excludeLayers = exclusionsInitiales;
    }

    private void OnDisable() => ArreterRecul();
}
