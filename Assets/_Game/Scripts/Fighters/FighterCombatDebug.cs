using UnityEngine;

[RequireComponent(typeof(FighterCombat))]
public class FighterCombatDebug : MonoBehaviour
{
    [SerializeField] private bool afficherGizmos = true;

    private void OnDrawGizmos()
    {
        if (!afficherGizmos || !enabled) return;
        FighterCombat combat = GetComponent<FighterCombat>();
        if (!combat.enabled) return;
        Color couleurInitiale = Gizmos.color;
        FighterHealth adversaire = combat.Adversaire;
        bool cibleValide = adversaire != null && adversaire.EstVivant;
        Gizmos.color = !cibleValide ? Color.gray : combat.PeutToucher() ? Color.green : Color.red;
        Vector3 centre = transform.position;
        const int segments = 48;
        Vector3 precedent = centre + Vector3.right * combat.Portee;
        for (int i = 1; i <= segments; i++)
        {
            float angle = i * 2f * Mathf.PI / segments;
            Vector3 point = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * combat.Portee;
            Gizmos.DrawLine(precedent, point);
            precedent = point;
        }
        if (adversaire != null)
        {
            Vector3 cible = adversaire.transform.position;
            cible.y = centre.y;
            Gizmos.DrawLine(centre, cible);
            Gizmos.DrawWireSphere(cible, 0.08f);
        }
        Gizmos.color = couleurInitiale;
    }
}
