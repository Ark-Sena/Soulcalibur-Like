using UnityEngine;

// Une lame qui passe d'un segment au suivant balaie deux triangles, même à 50 Hz.
internal static class BalayageFrappe
{
    public static bool ToucheSphere(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 centre, float rayon)
    {
        return ProcheDuTriangle(centre, a, b, d, rayon) || ProcheDuTriangle(centre, d, c, a, rayon);
    }

    public static bool ProcheDuSegment(Vector3 point, Vector3 debut, Vector3 fin, float rayon)
    {
        Vector3 axe = fin - debut;
        float t = axe.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - debut, axe) / axe.sqrMagnitude) : 0f;
        return (point - (debut + axe * t)).sqrMagnitude <= rayon * rayon;
    }

    private static bool ProcheDuTriangle(Vector3 point, Vector3 a, Vector3 b, Vector3 c, float rayon)
    {
        Vector3 normale = Vector3.Cross(b - a, c - a);
        float distanceSignee = Vector3.Dot(point - a, normale);
        if (distanceSignee * distanceSignee > rayon * rayon * normale.sqrMagnitude) return false;

        // Si la projection est dans la face, la distance au plan suffit. Sinon tester les bords.
        if (normale.sqrMagnitude > 0f &&
            Vector3.Dot(Vector3.Cross(b - a, point - a), normale) >= 0f &&
            Vector3.Dot(Vector3.Cross(c - b, point - b), normale) >= 0f &&
            Vector3.Dot(Vector3.Cross(a - c, point - c), normale) >= 0f) return true;
        return ProcheDuSegment(point, a, b, rayon) || ProcheDuSegment(point, b, c, rayon) ||
            ProcheDuSegment(point, c, a, rayon);
    }
}
