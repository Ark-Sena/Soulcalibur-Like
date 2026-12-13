using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class EffetFinManche : MonoBehaviour
{
    private const float FractionDebutRetour = 0.37f;
    private const float DureeFonduFlash = 0.16f;

    [SerializeField] private BattleManager gestionnaire;
    [SerializeField] private BattlePauseMenu pause;
    [SerializeField] private FighterHealth combattantBleu;
    [SerializeField] private FighterHealth combattantRouge;
    [SerializeField] private Image flash;
    [SerializeField, Range(0.1f, 1f)] private float vitesseRalentissement = 0.28f;
    [SerializeField, Min(0.05f)] private float duree = 0.55f;
    [SerializeField, Range(0f, 0.4f)] private float opaciteFlash = 0.13f;

    private bool etaitActif;
    private bool effetActif;
    private float temps;

    private void OnEnable()
    {
        if (gestionnaire == null) return;
        etaitActif = gestionnaire.CombatActif;
        gestionnaire.EtatModifie += ObserverManche;
    }

    private void OnDisable()
    {
        if (gestionnaire != null) gestionnaire.EtatModifie -= ObserverManche;
        Terminer();
    }

    private void ObserverManche()
    {
        bool actif = gestionnaire.CombatActif;
        bool vientDeFinir = etaitActif && !actif;
        etaitActif = actif;
        if (!vientDeFinir || TransitionScene.EnCours) return;

        var fin = new FinManchePresentation(gestionnaire, combattantBleu, combattantRouge);
        if (!fin.Ko && !fin.SortieDuRing) return;
        temps = 0f;
        effetActif = true;
        if (!EstEnPause())
        {
            Time.timeScale = vitesseRalentissement;
            AfficherFlash(opaciteFlash);
        }
    }

    private void Update()
    {
        if (!effetActif) return;
        if ((gestionnaire != null && gestionnaire.CombatActif) || TransitionScene.EnCours)
        {
            Terminer();
            return;
        }
        if (EstEnPause())
        {
            AfficherFlash(0f);
            return;
        }

        temps += Time.unscaledDeltaTime;
        if (temps >= duree)
        {
            Terminer();
            return;
        }

        float retour = Mathf.InverseLerp(duree * FractionDebutRetour, duree, temps);
        Time.timeScale = Mathf.SmoothStep(vitesseRalentissement, 1f, retour);
        AfficherFlash(opaciteFlash * (1f - Mathf.Clamp01(temps / DureeFonduFlash)));
    }

    private bool EstEnPause() => Time.timeScale <= 0f || (pause != null && pause.EnPause);

    private void Terminer()
    {
        if (!effetActif) return;
        effetActif = false;
        if (!EstEnPause()) Time.timeScale = 1f;
        AfficherFlash(0f);
    }

    private void AfficherFlash(float alpha)
    {
        if (flash == null) return;
        Color couleur = flash.color;
        couleur.a = alpha;
        flash.color = couleur;
    }
}
