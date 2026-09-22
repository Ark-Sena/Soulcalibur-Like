using UnityEngine;
using UnityEngine.InputSystem;

public class FighterCombat : MonoBehaviour
{
    [Header("Cible")]
    [SerializeField] private FighterHealth adversaire;
    [SerializeField, Min(0f)] private float portee = 1.6f;

    [Header("Dégâts par touche")]
    [SerializeField, Min(0)] private int degatsX = 10;
    [SerializeField, Min(0)] private int degatsY = 15;
    [SerializeField, Min(0)] private int degatsB = 20;

    [Header("Débogage")]
    [SerializeField] private bool afficherGizmos = true;

    private void Update()
    {
        Gamepad manette = Gamepad.current;
        Keyboard clavier = Keyboard.current;

        // Un coup par appui. Les boutons correspondent à X/Y/B sur une manette Xbox.
        if (manette?.buttonWest.wasPressedThisFrame == true || clavier?.xKey.wasPressedThisFrame == true)
            Frapper(degatsX);
        else if (manette?.buttonNorth.wasPressedThisFrame == true || clavier?.yKey.wasPressedThisFrame == true)
            Frapper(degatsY);
        else if (manette?.buttonEast.wasPressedThisFrame == true || clavier?.bKey.wasPressedThisFrame == true)
            Frapper(degatsB);
    }

    private void Frapper(int degats)
    {
        if (!PeutToucher()) return;

        adversaire.DefinirPointsVie(adversaire.PointsVie - Mathf.Max(0, degats));
    }

    private bool PeutToucher()
    {
        if (adversaire == null || adversaire.PointsVie <= 0) return false;
        // Portée mesurée entre les centres des combattants, sur le plan du sol.
        Vector3 ecart = adversaire.transform.position - transform.position;
        ecart.y = 0f;
        return ecart.sqrMagnitude <= portee * portee;
    }

    private void OnDrawGizmos()
    {
        if (!afficherGizmos || !enabled) return;

        Color couleurInitiale = Gizmos.color;
        bool cibleValide = adversaire != null && adversaire.PointsVie > 0;
        Gizmos.color = !cibleValide ? Color.gray : PeutToucher() ? Color.green : Color.red;

        // Un cercle horizontal représente la portée réelle, qui ignore la hauteur.
        Vector3 centre = transform.position;
        const int segments = 48;
        Vector3 precedent = centre + Vector3.right * portee;
        for (int i = 1; i <= segments; i++)
        {
            float angle = i * 2f * Mathf.PI / segments;
            Vector3 point = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * portee;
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
