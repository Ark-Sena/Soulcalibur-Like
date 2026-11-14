using UnityEngine;

[DisallowMultipleComponent]
public class FighterAttackZone : MonoBehaviour
{
    [Header("Ouvertures provisoires Horizontal / Vertical / Kick (degrés)")]
    [Tooltip("Ouverture totale du secteur devant le combattant. Ces valeurs ne décrivent pas encore des coups SCII précis.")]
    [SerializeField, Range(0f, 180f)] private float ouvertureHorizontal = 180f;
    [SerializeField, Range(0f, 180f)] private float ouvertureVertical = 30f;
    [SerializeField, Range(0f, 180f)] private float ouvertureKick = 180f;

    public float Ouverture(CombatAction action)
    {
        switch (action)
        {
            case CombatAction.Horizontal:
                return Mathf.Clamp(ouvertureHorizontal, 0f, 180f);
            case CombatAction.Vertical:
                return Mathf.Clamp(ouvertureVertical, 0f, 180f);
            case CombatAction.Kick:
                return Mathf.Clamp(ouvertureKick, 0f, 180f);
            default:
                return 0f;
        }
    }

    public bool Contient(CombatAction action, Vector3 position, float portee)
    {
        Vector3 ecart = position - transform.position;
        ecart.y = 0f;
        Vector3 avant = AvantHorizontal();

        // Même distance qu'avant, avec une exclusion stricte de l'arrière.
        if (ecart.magnitude > portee || Vector3.Dot(avant, ecart) <= 0f)
            return false;

        float ouverture = Ouverture(action);
        return ouverture > 0f && Vector3.Angle(avant, ecart) <= ouverture * 0.5f;
    }

    public Vector3 PointSurArc(CombatAction action, float portee, float progression)
    {
        float angle = (Mathf.Clamp01(progression) - 0.5f) * Ouverture(action);
        Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * AvantHorizontal();
        return transform.position + direction * Mathf.Max(0f, portee);
    }

    private Vector3 AvantHorizontal()
    {
        Vector3 avant = transform.forward;
        avant.y = 0f;
        return avant.normalized;
    }
}
