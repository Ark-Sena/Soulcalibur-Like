using UnityEngine;

[DisallowMultipleComponent]
public class FighterAttackZone : MonoBehaviour
{
    public bool Contient(Vector3 position, float portee, float ouverture)
    {
        Vector3 ecart = position - transform.position;
        ecart.y = 0f;
        Vector3 avant = AvantHorizontal();

        // Même distance qu'avant, avec une exclusion stricte de l'arrière.
        if (ecart.magnitude > portee || Vector3.Dot(avant, ecart) <= 0f)
            return false;

        return ouverture > 0f && Vector3.Angle(avant, ecart) <= ouverture * 0.5f;
    }

    public Vector3 PointSurArc(float ouverture, float portee, float progression)
    {
        float angle = (Mathf.Clamp01(progression) - 0.5f) * ouverture;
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
