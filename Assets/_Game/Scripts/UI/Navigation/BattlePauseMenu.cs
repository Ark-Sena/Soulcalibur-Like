using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
[RequireComponent(typeof(SceneNavigation))]
public class BattlePauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject affichageCombat;
    [SerializeField] private GameObject panneauPause;
    [SerializeField] private Button boutonReprendre;
    [SerializeField] private EventSystem systemeEvenements;
    [SerializeField] private InputActionReference actionPause;
    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private BattleManager gestionnaire;
    [SerializeField] private ListeCoups listeCoups;
    [SerializeField] private Button boutonListeCoups;

    [Header("Commandes et mannequin (facultatifs)")]
    [SerializeField] private PanneauCommandes panneauCommandes;
    [SerializeField] private Button boutonCommandes;
    [SerializeField] private TrainingDummy mannequin;
    [SerializeField] private Button boutonMannequin;
    [SerializeField] private TMP_Text texteMannequin;

    private bool enPause;
    private float vitesseAvantPause = 1f;

    private void Start()
    {
        if (boutonListeCoups != null)
            boutonListeCoups.gameObject.SetActive(true);

        bool training = GameModeSelection.ModeChoisi == GameMode.Training;
        if (boutonMannequin != null)
            boutonMannequin.gameObject.SetActive(training && mannequin != null);

        ActualiserLibelleMannequin();
    }

    private void Update()
    {
        bool pause = actionPause.action.WasPerformedThisFrame();
        bool retour = actionRetour.action.WasPerformedThisFrame();
        if (enPause && listeCoups != null && listeCoups.gameObject.activeSelf && retour)
            FermerListeCoups();
        else if (enPause && panneauCommandes != null && panneauCommandes.gameObject.activeSelf && retour)
            FermerCommandes();
        else if (pause)
        {
            if (enPause) Reprendre();
            else OuvrirPause();
        }
        else if (enPause && retour)
            Reprendre();
    }

    public void OuvrirPause()
    {
        if (enPause || gestionnaire.MatchTermine) return;
        vitesseAvantPause = Time.timeScale;
        enPause = true;
        Time.timeScale = 0f;
        MenuAudio.JouerSon(TypeSonMenu.Pause);
        affichageCombat.SetActive(false);
        panneauPause.SetActive(true);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        ActualiserLibelleMannequin();
        systemeEvenements.sendNavigationEvents = true;
        systemeEvenements.SetSelectedGameObject(boutonReprendre.gameObject);
    }

    public void OuvrirListeCoups()
    {
        if (!enPause || listeCoups == null) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        panneauPause.SetActive(false);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        listeCoups.gameObject.SetActive(true);
        listeCoups.Ouvrir();
    }

    public void FermerListeCoups()
    {
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        if (listeCoups != null) listeCoups.gameObject.SetActive(false);
        panneauPause.SetActive(true);
        systemeEvenements.SetSelectedGameObject(boutonListeCoups != null ? boutonListeCoups.gameObject : boutonReprendre.gameObject);
    }

    public void OuvrirCommandes()
    {
        if (!enPause || panneauCommandes == null) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        panneauPause.SetActive(false);
        if (listeCoups != null) listeCoups.gameObject.SetActive(false);
        panneauCommandes.gameObject.SetActive(true);
        panneauCommandes.ActualiserTextes();
        Button boutonRetour = panneauCommandes.GetComponentInChildren<Button>();
        if (boutonRetour != null)
            systemeEvenements.SetSelectedGameObject(boutonRetour.gameObject);
    }

    public void FermerCommandes()
    {
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        panneauPause.SetActive(true);
        systemeEvenements.SetSelectedGameObject(boutonCommandes != null ? boutonCommandes.gameObject : boutonReprendre.gameObject);
    }

    public void ChangerComportementMannequin()
    {
        if (mannequin == null || GameModeSelection.ModeChoisi != GameMode.Training) return;
        MenuAudio.JouerSon(TypeSonMenu.Curseur);
        mannequin.PasserAuComportementSuivant();
        ActualiserLibelleMannequin();
    }

    public void Reprendre()
    {
        if (!enPause) return;
        enPause = false;
        Time.timeScale = vitesseAvantPause;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        panneauPause.SetActive(false);
        if (listeCoups != null) listeCoups.gameObject.SetActive(false);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        affichageCombat.SetActive(true);
        systemeEvenements.SetSelectedGameObject(null);
        systemeEvenements.sendNavigationEvents = false;
    }

    public void RetourMenuPrincipal()
    {
        Reprendre();
        GetComponent<SceneNavigation>().LoadScene("MainMenu");
    }

    private void ActualiserLibelleMannequin()
    {
        if (texteMannequin != null && mannequin != null)
            texteMannequin.text = $"MANNEQUIN : {mannequin.LibelleComportement.ToUpperInvariant()}";
    }

    private void OnDisable()
    {
        if (enPause) Reprendre();
    }
}
