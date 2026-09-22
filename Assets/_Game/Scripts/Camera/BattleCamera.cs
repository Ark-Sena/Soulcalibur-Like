using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Camera))]
public class BattleCamera : MonoBehaviour
{
    [Header("Combattants")]
    [FormerlySerializedAs("blueFighter")]
    [SerializeField] private Transform combattantBleu;
    [FormerlySerializedAs("redFighter")]
    [SerializeField] private Transform combattantRouge;

    [Header("Cadrage")]
    [FormerlySerializedAs("minimumDistance")]
    [SerializeField, Min(1f)] private float distanceMinimale = 9f;
    [FormerlySerializedAs("height")]
    [SerializeField, Min(0f)] private float hauteur = 4.2f;
    [FormerlySerializedAs("targetHeight")]
    [SerializeField] private float hauteurCible = -0.2f;
    [FormerlySerializedAs("framingMargin")]
    [SerializeField, Min(0f)] private float margeCadrage = 1.5f;

    [Header("Suivi")]
    [FormerlySerializedAs("followSpeed")]
    [SerializeField, Min(0.1f)] private float vitesseSuivi = 10f;

    private Camera cameraVue;
    private Vector3 directionCamera;

    private void Awake()
    {
        cameraVue = GetComponent<Camera>();
        if (combattantBleu == null || combattantRouge == null)
        {
            Debug.LogError("BattleCamera : renseigner les deux combattants.", this);
            enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (combattantBleu == null || combattantRouge == null) return;
        Follow(Time.deltaTime);
    }

    private void Follow(float tempsEcoule)
    {
        Vector3 axeCombattants = combattantRouge.position - combattantBleu.position;
        axeCombattants.y = 0f;
        if (axeCombattants.sqrMagnitude < 0.0001f) return;

        Vector3 cible = (combattantBleu.position + combattantRouge.position) * 0.5f;
        cible += Vector3.up * hauteurCible;
        Vector3 directionSouhaitee = Vector3.Cross(Vector3.up, axeCombattants.normalized);

        // Lissage indépendant du nombre d’images par seconde.
        float facteurLissage = 1f - Mathf.Exp(-vitesseSuivi * tempsEcoule);

        // Tourne avec l’axe du combat, en gardant le bleu à gauche et le rouge à droite.
        if (directionCamera.sqrMagnitude < 0.001f) directionCamera = directionSouhaitee;
        directionCamera = Vector3.Slerp(directionCamera, directionSouhaitee, facteurLissage).normalized;

        float distance = GetFramingDistance(axeCombattants.magnitude);
        Vector3 positionSouhaitee = cible + directionCamera * distance + Vector3.up * hauteur;
        transform.position = Vector3.Lerp(transform.position, positionSouhaitee, facteurLissage);
        transform.LookAt(cible, Vector3.up);
    }

    private float GetFramingDistance(float distanceCombattants)
    {
        // Distance nécessaire pour afficher les deux combattants avec une marge.
        float demiLargeur = distanceCombattants * 0.5f + margeCadrage;
        float demiChampVision = cameraVue.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float rapportImage = Mathf.Max(0.1f, cameraVue.aspect);
        float distanceNecessaire = demiLargeur / (Mathf.Tan(demiChampVision) * rapportImage);
        return Mathf.Max(distanceMinimale, distanceNecessaire);
    }
}
