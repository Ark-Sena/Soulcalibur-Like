using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InterfaceCombat : MonoBehaviour
{
    [SerializeField] private BattleManager gestionnaire;

    [Header("Éléments de l’interface")]
    [SerializeField] private TMP_Text texteTemps;
    [SerializeField] private GameObject cadreChrono;
    [SerializeField] private TMP_Text texteRound;
    [SerializeField] private Image[] marqueursBleus;
    [SerializeField] private Image[] marqueursRouges;
    [SerializeField] private FighterHealth combattantBleu;
    [SerializeField] private FighterHealth combattantRouge;

    [Header("Annonces animées")]
    [SerializeField, Min(0.1f)] private float dureeAnnonceFight = 0.85f;
    [SerializeField, Min(0.1f)] private float dureeAnnonceTraining = 1.2f;
    [SerializeField] private Color couleurTempsNormal = Color.white;
    [SerializeField] private Color couleurTempsAlerte = new Color(1f, 0.32f, 0.24f, 1f);

    [Header("Fin du Versus")]
    [SerializeField] private GameObject panneauResultat;
    [SerializeField] private TMP_Text resultat;
    [SerializeField] private Button boutonRevanche;
    [SerializeField] private EventSystem systemeEvenements;

    private bool combatActifPrecedent;
    private bool etatInitialise;
    private bool annonceTemporaire;
    private Coroutine animationAnnonce;
    private Vector3 echelleBaseRound = Vector3.one;

    private void Awake()
    {
        if (texteRound != null)
            echelleBaseRound = texteRound.rectTransform.localScale;
        if (texteTemps != null)
            couleurTempsNormal = texteTemps.color;
    }

    private void OnEnable()
    {
        if (gestionnaire == null) return;
        gestionnaire.EtatModifie += ActualiserAffichage;
        ActualiserAffichage();
    }

    private void OnDisable()
    {
        if (gestionnaire != null)
            gestionnaire.EtatModifie -= ActualiserAffichage;

        if (animationAnnonce != null)
        {
            StopCoroutine(animationAnnonce);
            animationAnnonce = null;
            if (texteRound != null)
                ReglerAspectAnnonce(1f, 1f);
        }

        if (annonceTemporaire && texteRound != null)
            texteRound.gameObject.SetActive(false);
        annonceTemporaire = false;
    }

    private void ActualiserAffichage()
    {
        ActualiserChrono();
        ActualiserMarqueurs(marqueursBleus, gestionnaire.VictoiresBleues);
        ActualiserMarqueurs(marqueursRouges, gestionnaire.VictoiresRouges);

        if (gestionnaire.MatchTermine && panneauResultat != null && !panneauResultat.activeSelf)
        {
            if (animationAnnonce != null) StopCoroutine(animationAnnonce);
            animationAnnonce = null;
            annonceTemporaire = false;
            resultat.text = $"{gestionnaire.MessageRound}\n{gestionnaire.VictoiresBleues} - {gestionnaire.VictoiresRouges}";
            if (texteRound != null) texteRound.gameObject.SetActive(false);
            panneauResultat.SetActive(true);
            systemeEvenements.sendNavigationEvents = true;
            systemeEvenements.SetSelectedGameObject(boutonRevanche.gameObject);
            return;
        }

        ActualiserAnnonceRound();
    }

    private void ActualiserChrono()
    {
        bool training = GameModeSelection.ModeChoisi == GameMode.Training;
        if (cadreChrono != null)
            cadreChrono.SetActive(!training);

        if (texteTemps == null) return;
        texteTemps.enabled = !training;
        if (training) return;

        texteTemps.text = gestionnaire.SecondesRestantes.ToString("00");
        texteTemps.color = gestionnaire.CombatActif && gestionnaire.SecondesRestantes <= 10
            ? couleurTempsAlerte
            : couleurTempsNormal;
    }

    private void ActualiserAnnonceRound()
    {
        if (texteRound == null) return;
        bool training = GameModeSelection.ModeChoisi == GameMode.Training;
        bool actif = gestionnaire.CombatActif;

        if (!etatInitialise)
        {
            etatInitialise = true;
            combatActifPrecedent = actif;
            if (training)
                AfficherAnnonce("ENTRAÎNEMENT", dureeAnnonceTraining);
            else if (!actif)
                AfficherAnnonce(LibelleDebutManche(), 0f);
            return;
        }

        if (actif && !combatActifPrecedent)
        {
            combatActifPrecedent = true;
            AfficherAnnonce(training ? "ENTRAÎNEMENT" : "FIGHT!", training ? dureeAnnonceTraining : dureeAnnonceFight);
            return;
        }

        if (!actif && combatActifPrecedent)
        {
            combatActifPrecedent = false;
            AfficherAnnonce(LibelleFinManche(training), 0f);
            return;
        }

        if (!actif && !training && !gestionnaire.MatchTermine && gestionnaire.MessageRound.StartsWith("ROUND"))
            AfficherAnnonce(LibelleDebutManche(), 0f);
    }

    private string LibelleDebutManche()
    {
        if (gestionnaire.VictoiresBleues == 1 && gestionnaire.VictoiresRouges == 1)
            return "FINAL BATTLE";
        return $"BATTLE {gestionnaire.NumeroRound}";
    }

    private string LibelleFinManche(bool training)
    {
        string brut = gestionnaire.MessageRound;
        if (training) return brut;

        var fin = new FinManchePresentation(gestionnaire, combattantBleu, combattantRouge);
        if (fin.VictoireParfaite)
            return $"PERFECT!\n<size=62%>{brut}</size>";

        if (fin.TempsEcoule)
            return $"TIME OVER\n<size=62%>{brut}</size>";

        return brut;
    }

    private void AfficherAnnonce(string message, float dureeVisible)
    {
        if (animationAnnonce != null) StopCoroutine(animationAnnonce);
        annonceTemporaire = dureeVisible > 0f;
        animationAnnonce = StartCoroutine(AnimerAnnonce(message, dureeVisible));
    }

    private IEnumerator AnimerAnnonce(string message, float dureeVisible)
    {
        texteRound.gameObject.SetActive(true);
        texteRound.text = message;

        const float dureeEntree = 0.14f;
        float t = 0f;
        while (t < dureeEntree)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dureeEntree);
            float echelle = Mathf.Lerp(1.32f, 1f, 1f - (1f - p) * (1f - p));
            ReglerAspectAnnonce(echelle, p);
            yield return null;
        }

        ReglerAspectAnnonce(1f, 1f);

        if (dureeVisible <= 0f)
        {
            animationAnnonce = null;
            yield break;
        }

        yield return new WaitForSecondsRealtime(dureeVisible);

        const float dureeSortie = 0.22f;
        t = 0f;
        while (t < dureeSortie)
        {
            t += Time.unscaledDeltaTime;
            ReglerAspectAnnonce(1f, 1f - Mathf.Clamp01(t / dureeSortie));
            yield return null;
        }

        texteRound.gameObject.SetActive(false);
        ReglerAspectAnnonce(1f, 1f);
        annonceTemporaire = false;
        animationAnnonce = null;
    }

    private void ReglerAspectAnnonce(float echelle, float alpha)
    {
        texteRound.rectTransform.localScale = echelleBaseRound * echelle;
        Color couleur = texteRound.color;
        couleur.a = alpha;
        texteRound.color = couleur;
    }

    private static void ActualiserMarqueurs(Image[] marqueurs, int victoires)
    {
        if (marqueurs == null) return;
        for (int i = 0; i < marqueurs.Length; i++)
            if (marqueurs[i] != null)
                marqueurs[i].enabled = i < victoires;
    }
}
