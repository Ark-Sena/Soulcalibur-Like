using UnityEngine;

[RequireComponent(typeof(FighterCombat), typeof(FighterAttackZone))]
public class FighterCombatDebug : MonoBehaviour
{
    [SerializeField] private bool afficherGizmos = true;
    [SerializeField] private bool afficherToutesLesZonesAuRepos = true;
    [Tooltip("Groupes de contact à dessiner au repos. Pendant un coup, la frappe en cours a priorité.")]
    [SerializeField] private CombatAction attaqueAVisualiser = CombatAction.Horizontal;
#pragma warning disable CS0414 // Les libellés de hauteur sont réservés à l’éditeur.
    [SerializeField] private bool afficherHauteurs = true;
#pragma warning restore CS0414

    private void OnDrawGizmos()
    {
        if (!afficherGizmos || !enabled) return;
        FighterCombat combat = GetComponent<FighterCombat>();
        if (combat == null || !combat.enabled) return;
        CombatAction action = combat.AttaqueEnCours ? combat.AttaqueActuelle : attaqueAVisualiser;
        var attaque = combat.LireAttaque(action);
        FighterProjection projection = GetComponent<FighterProjection>();
        bool saisie = projection != null && projection.EtatAnimator == EtatProjection.Tentative;
        var zone = GetComponent<FighterAttackZone>();
        Color initiale = Gizmos.color;
        if (afficherToutesLesZonesAuRepos && !combat.AttaqueEnCours && !saisie)
        {
            Gizmos.color = Color.gray;
            zone.Dessiner((GroupeFrappe)(-1));
        }
        Gizmos.color = combat.FenetreActive ? Color.yellow : Color.cyan;
        zone.Dessiner(saisie ? FighterProjection.ZonesSaisie : attaque.zones);
        Gizmos.color = initiale;
#if UNITY_EDITOR
        if (afficherHauteurs && TryGetComponent(out FighterGuard garde))
        {
            string coup = saisie ? "Saisie haute" : $"{action} ({attaque.hauteur})";
            string posture = garde.Posture == PostureGarde.Aucune
                ? (garde.AccroupiSansGarde ? "accroupi" : "debout") : $"garde {garde.Posture}";
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.8f, $"{coup} · {posture}");
        }
#endif
    }
}
