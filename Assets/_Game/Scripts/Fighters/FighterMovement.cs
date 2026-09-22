using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.InputSystem;

public class FighterMovement : MonoBehaviour
{
    [Header("Références")]
    [FormerlySerializedAs("inputActions")]
    [SerializeField] private InputActionAsset actionsEntree;
    [FormerlySerializedAs("opponent")]
    [SerializeField] private Transform adversaire;

    [Header("Déplacement")]
    [FormerlySerializedAs("movementSpeed")]
    [SerializeField, Min(0f)] private float vitesseDeplacement = 3f;
    [FormerlySerializedAs("minimumDistance")]
    [SerializeField, Min(0.01f)] private float distanceMinimale = 1f;

    private InputAction actionDeplacement;
    private Transform cameraDeplacement;
    private bool directionMaintenue;
    private float coteAdversaire = 1f;

    private void Awake()
    {
        if (actionsEntree == null || adversaire == null)
        {
            Debug.LogError("FighterMovement : renseigner les actions et l’adversaire.", this);
            enabled = false;
            return;
        }

        // Copie de l’action existante pour gérer son activation indépendamment de l’UI.
        actionDeplacement = actionsEntree.FindAction("Player/Move", true).Clone();
        Camera cameraPrincipale = Camera.main;
        cameraDeplacement = cameraPrincipale != null ? cameraPrincipale.transform : null;
    }

    private void OnEnable() => actionDeplacement?.Enable();

    private void OnDisable()
    {
        actionDeplacement?.Disable();
        directionMaintenue = false;
    }

    private void OnDestroy() => actionDeplacement?.Dispose();

    private void Update()
    {
        if (actionDeplacement == null || adversaire == null) return;

        Move(actionDeplacement.ReadValue<Vector2>(), Time.deltaTime);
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
            transform.position = position;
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
