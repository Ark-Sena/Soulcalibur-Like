using UnityEngine;

[RequireComponent(typeof(FighterCombat))]
public class FighterCombatDebug : MonoBehaviour
{
    [SerializeField] private bool afficherGizmos = true;
    [SerializeField] private bool afficherToutesLesZonesAuRepos = true;
    [Tooltip("Au repos, le trait vert/rouge vers l'adversaire teste cette attaque. Pendant un coup, il teste l'attaque en cours.")]
    [SerializeField] private CombatAction attaqueAVisualiser = CombatAction.Horizontal;
    [Tooltip("Niveaux visuels indicatifs pour High / Mid / Low, sans modifier la géométrie horizontale des touches.")]
    [SerializeField] private bool afficherHauteurs = true;

    private void OnDrawGizmos()
    {
        if (!afficherGizmos || !enabled) return;
        FighterCombat combat = GetComponent<FighterCombat>();
        FighterAttackZone zone = GetComponent<FighterAttackZone>();
        if (combat == null || !combat.enabled || zone == null) return;
        Color couleurInitiale = Gizmos.color;
        CombatAction action = combat.AttaqueEnCours ? combat.AttaqueActuelle : attaqueAVisualiser;

        if (!combat.AttaqueEnCours && afficherToutesLesZonesAuRepos)
        {
            FighterAttackProfile.Attaque horizontal = combat.LireAttaque(CombatAction.Horizontal);
            FighterAttackProfile.Attaque kick = combat.LireAttaque(CombatAction.Kick);
            bool kickIdentique = Mathf.Approximately(combat.PorteeContreAdversaire(horizontal), combat.PorteeContreAdversaire(kick)) &&
                Mathf.Approximately(horizontal.ouverture, kick.ouverture) && horizontal.hauteur == kick.hauteur;
            DessinerZone(zone, combat, CombatAction.Horizontal, kickIdentique ? "Horizontal / Kick" : "Horizontal");
            DessinerZone(zone, combat, CombatAction.Vertical, "Vertical");
            if (!kickIdentique) DessinerZone(zone, combat, CombatAction.Kick, "Kick");
            DessinerZone(zone, combat, CombatAction.PiedBas, "Pied bas (1K)");
        }
        else
        {
            string libelle = action.ToString();
            if (combat.AttaqueEnCours) libelle += combat.FenetreActive ? " (Active)" : " (attaque)";
            DessinerZone(zone, combat, action, libelle);
        }

        if (combat.FenetreActive)
        {
            Gizmos.color = Color.yellow;
            // Repère au-dessus de la capsule pour rester visible.
            Gizmos.DrawSphere(transform.position + Vector3.up * 1.1f, 0.07f);
        }

        FighterHealth adversaire = combat.Adversaire;
        if (adversaire != null)
        {
            Gizmos.color = !adversaire.EstVivant ? Color.gray : combat.PeutToucher(action) ? Color.green : Color.red;
            Vector3 cible = adversaire.transform.position;
            cible.y = transform.position.y;
            Gizmos.DrawLine(transform.position, cible);
            Gizmos.DrawWireSphere(cible, 0.08f);
        }

#if UNITY_EDITOR
        FighterGuard garde = GetComponent<FighterGuard>();
        PostureGarde posture = garde != null ? garde.Posture : PostureGarde.Aucune;
        string libellePosture = posture switch
        {
            PostureGarde.Haute => "Garde debout",
            PostureGarde.Basse => "Garde accroupie",
            _ => "Debout"
        };
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1.35f, libellePosture,
            new GUIStyle(UnityEditor.EditorStyles.boldLabel) { normal = { textColor = Color.white } });
#endif
        Gizmos.color = couleurInitiale;
    }

    private void DessinerZone(FighterAttackZone zone, FighterCombat combat, CombatAction action, string libelle)
    {
        FighterAttackProfile.Attaque attaque = combat.LireAttaque(action);
        float portee = combat.PorteeContreAdversaire(attaque);
        float ouverture = Mathf.Clamp(attaque.ouverture, 0f, 180f);
        AttackHeight hauteur = attaque.hauteur;
        Vector3 decalage = !afficherHauteurs ? Vector3.zero : Vector3.up *
            (hauteur == AttackHeight.High ? 0.65f : hauteur == AttackHeight.Low ? -0.65f : 0f);
        Color couleur = action == CombatAction.Horizontal ? new Color(1f, 0.6f, 0f)
            : action == CombatAction.Vertical ? Color.cyan : new Color(0.9f, 0.3f, 1f);
        Gizmos.color = couleur;
        Vector3 centre = transform.position + decalage;
        Vector3 debut = zone.PointSurArc(ouverture, portee, 0f) + decalage;
        Vector3 fin = zone.PointSurArc(ouverture, portee, 1f) + decalage;
        Gizmos.DrawLine(centre, debut);
        Gizmos.DrawLine(centre, fin);

#if UNITY_EDITOR
        if (portee > 0f)
        {
            using (new UnityEditor.Handles.DrawingScope(couleur))
                UnityEditor.Handles.DrawWireArc(centre, Vector3.up, (debut - centre).normalized, ouverture, portee);
        }
        UnityEditor.Handles.Label(zone.PointSurArc(ouverture, portee, 0.25f) + decalage + Vector3.up * 0.15f,
            $"{libelle} : {hauteur} / {ouverture:0.#}°", new GUIStyle(UnityEditor.EditorStyles.boldLabel) { normal = { textColor = couleur } });
#endif
    }
}
