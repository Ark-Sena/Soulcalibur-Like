using UnityEngine;
using UnityEngine.Serialization;

public class FighterMovement : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterInput commandes;
    [FormerlySerializedAs("opponent")]
    [SerializeField] private Transform adversaire;

    [Header("Déplacement")]
    [FormerlySerializedAs("movementSpeed")]
    [SerializeField, Min(0f)] private float vitesseDeplacement = 3f;
    [FormerlySerializedAs("minimumDistance")]
    [SerializeField, Min(0.01f)] private float distanceMinimale = 1f;

    private Transform cameraDeplacement;
    private bool directionMaintenue;
    private float coteAdversaire = 1f;
    private FighterCombat combat;
    private FighterReaction reaction;
    private FighterGuard garde;
    private FighterRingOut sortieRing;

    private void Awake()
    {
        if (commandes == null || adversaire == null)
        {
            Debug.LogError("FighterMovement : renseigner les actions et l’adversaire.", this);
            enabled = false;
            return;
        }

        Camera cameraPrincipale = Camera.main;
        cameraDeplacement = cameraPrincipale != null ? cameraPrincipale.transform : null;
        combat = GetComponent<FighterCombat>();
        reaction = GetComponent<FighterReaction>();
        garde = GetComponent<FighterGuard>();
        sortieRing = GetComponent<FighterRingOut>();
    }

    private void OnDisable()
    {
        directionMaintenue = false;
    }

    private void Update()
    {
        if (commandes == null || adversaire == null) return;

        if (combat == null) combat = GetComponent<FighterCombat>();
        if (reaction == null) reaction = GetComponent<FighterReaction>();
        if (garde == null) garde = GetComponent<FighterGuard>();
        if (sortieRing == null) sortieRing = GetComponent<FighterRingOut>();
        if ((sortieRing != null && sortieRing.EstSortiDuRing) ||
            (combat != null && combat.AttaqueEnCours) || (reaction != null && !reaction.PeutAgir))
        {
            directionMaintenue = false;
            return;
        }

        // Bas + G devient une posture, tout en gardant l'orientation vers l'adversaire.
        Move(garde != null && garde.EstAccroupi ? Vector2.zero : commandes.Deplacement, Time.deltaTime);
    }

    public void AppliquerRecul(Vector3 origine, float distance, bool autoriseEjection = false)
    {
        // Le recul reste possible quand le déplacement volontaire est bloqué.
        if (sortieRing == null) sortieRing = GetComponent<FighterRingOut>();
        if (sortieRing != null && sortieRing.EstSortiDuRing) return;
        Vector3 direction = transform.position - origine;
        direction.y = 0f;
        Vector3 position = transform.position + direction.normalized * Mathf.Max(0f, distance);
        transform.position = sortieRing != null ? sortieRing.LimiterDeplacement(position, autoriseEjection) : position;
        sortieRing?.VerifierEjection(autoriseEjection);
    }

    public void RamenerDansRing()
    {
        if (sortieRing == null) sortieRing = GetComponent<FighterRingOut>();
        if (sortieRing != null && !sortieRing.EstSortiDuRing)
            transform.position = sortieRing.LimiterDeplacement(transform.position);
    }

    public void AppliquerChute(float distance, float hauteurMinimale)
    {
        // La chute continue pendant l'annonce du résultat, même si les commandes sont désactivées.
        if (sortieRing == null) sortieRing = GetComponent<FighterRingOut>();
        if (sortieRing == null || !sortieRing.EstSortiDuRing) return;
        Vector3 position = transform.position;
        position.y = Mathf.Max(hauteurMinimale, position.y - Mathf.Max(0f, distance));
        transform.position = position;
    }

    private void Move(Vector2 entree, float tempsEcoule)
    {
        entree = Vector2.ClampMagnitude(entree, 1f);

        // Direction horizontale allant de l’adversaire vers ce combattant.
        Vector3 ecart = transform.position - adversaire.position;
        ecart.y = 0f;
        float distance = ecart.magnitude;
        Vector3 directionExterieure = distance > 0.001f ? ecart / distance : Vector3.back;

        bool entreeActive = entree.sqrMagnitude > 0.0001f;
        if (entreeActive && !directionMaintenue)
            UpdateOpponentSide(-directionExterieure);
        directionMaintenue = entreeActive;

        if (entreeActive)
        {
            // A/D approche ou recule ; W/S décrit un cercle autour de l’adversaire.
            float distanceParcourue = vitesseDeplacement * tempsEcoule;
            float approche = entree.x * coteAdversaire * distanceParcourue;
            float deplacementLateral = entree.y * coteAdversaire * distanceParcourue;
            float rayon = Mathf.Max(distanceMinimale, distance - approche);

            // Une longueur parcourue sur un cercle devient un angle (en degrés).
            float angleRotation = deplacementLateral / Mathf.Max(distance, distanceMinimale) * Mathf.Rad2Deg;
            directionExterieure = Quaternion.AngleAxis(angleRotation, Vector3.up) * directionExterieure;

            Vector3 position = adversaire.position + directionExterieure * rayon;
            position.y = transform.position.y;
            if (sortieRing != null)
            {
                position = sortieRing.LimiterDeplacement(position);
                Vector3 ecartLimite = position - adversaire.position;
                ecartLimite.y = 0f;
                // Au bord, refuse le pas si le cadrage dans le ring ferait chevaucher les capsules.
                if (ecartLimite.sqrMagnitude < distanceMinimale * distanceMinimale - 0.0001f)
                    position = transform.position;
            }
            transform.position = position;
            if (sortieRing != null)
            {
                Vector3 ecartFinal = position - adversaire.position;
                ecartFinal.y = 0f;
                if (ecartFinal.sqrMagnitude > 0.0001f) directionExterieure = ecartFinal.normalized;
            }
        }

        transform.rotation = Quaternion.LookRotation(-directionExterieure, Vector3.up);
    }

    private void UpdateOpponentSide(Vector3 directionVersAdversaire)
    {
        // Le côté est choisi au début de l’appui et conservé jusqu’au relâchement.
        Vector3 droiteCamera = cameraDeplacement != null ? cameraDeplacement.right : Vector3.right;
        droiteCamera.y = 0f;
        float cote = Vector3.Dot(directionVersAdversaire, droiteCamera.normalized);

        // Si les combattants sont alignés en profondeur, garde le côté précédent.
        if (Mathf.Abs(cote) > 0.05f)
            coteAdversaire = Mathf.Sign(cote);
    }
}
