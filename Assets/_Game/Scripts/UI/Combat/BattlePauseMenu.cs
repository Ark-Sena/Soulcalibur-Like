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
    [SerializeField] private GameObject voilePause;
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
    [SerializeField] private PanneauOptions panneauOptions;
    [SerializeField] private Button boutonOptions;
    [SerializeField] private Button boutonRetourMenu;

    private static readonly int TempsRefletPause = Shader.PropertyToID("_TempsRefletPausePAL");
    private float debutPause;
    private bool enPause;
    private bool repriseDemandee;
    private float vitesseAvantPause = 1f;
    public bool EnPause => enPause;

    private void Start()
    {
        bool training = GameModeSelection.ModeChoisi == GameMode.Training && mannequin != null;
        if (boutonMannequin != null)
            boutonMannequin.gameObject.SetActive(training);

        if (!training && boutonOptions != null && boutonRetourMenu != null)
        {
            Navigation options = boutonOptions.navigation;
            options.selectOnDown = boutonRetourMenu;
            boutonOptions.navigation = options;
            Navigation retour = boutonRetourMenu.navigation;
            retour.selectOnUp = boutonOptions;
            boutonRetourMenu.navigation = retour;
        }

        ActualiserLibelleMannequin();
    }

    private void Update()
    {
        if (enPause)
            Shader.SetGlobalFloat(TempsRefletPause, Time.unscaledTime - debutPause);
        if (TransitionScene.EnCours) return;
        bool pause = actionPause != null && actionPause.action != null && actionPause.action.WasPerformedThisFrame();
        bool retour = actionRetour != null && actionRetour.action != null && actionRetour.action.WasPerformedThisFrame();
        if (enPause && panneauOptions != null && panneauOptions.gameObject.activeSelf && retour)
            FermerOptions();
        else if (enPause && listeCoups != null && listeCoups.gameObject.activeSelf && retour)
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

    private void OuvrirPause()
    {
        if (enPause || (gestionnaire != null && gestionnaire.MatchTermine) || TransitionScene.EnCours) return;
        vitesseAvantPause = Time.timeScale;
        debutPause = Time.unscaledTime;
        enPause = true;
        Time.timeScale = 0f;
        MenuAudio.JouerSon(TypeSonMenu.Pause);
        if (affichageCombat != null) affichageCombat.SetActive(false);
        if (voilePause != null) voilePause.SetActive(true);
        if (panneauPause != null) panneauPause.SetActive(true);
        if (listeCoups != null) listeCoups.gameObject.SetActive(false);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        if (panneauOptions != null) panneauOptions.gameObject.SetActive(false);
        ActualiserLibelleMannequin();
        if (systemeEvenements != null)
        {
            systemeEvenements.sendNavigationEvents = true;
            if (boutonReprendre != null) systemeEvenements.SetSelectedGameObject(boutonReprendre.gameObject);
        }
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
        if (!enPause || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        if (listeCoups != null) listeCoups.gameObject.SetActive(false);
        if (panneauPause != null) panneauPause.SetActive(true);
        if (systemeEvenements != null)
            systemeEvenements.SetSelectedGameObject(boutonListeCoups != null ? boutonListeCoups.gameObject : boutonReprendre.gameObject);
    }

    public void OuvrirCommandes()
    {
        if (!enPause || panneauCommandes == null || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        if (panneauPause != null) panneauPause.SetActive(false);
        if (listeCoups != null) listeCoups.gameObject.SetActive(false);
        panneauCommandes.Ouvrir();
    }

    public void FermerCommandes()
    {
        if (!enPause || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        if (panneauPause != null) panneauPause.SetActive(true);
        if (systemeEvenements != null)
            systemeEvenements.SetSelectedGameObject(boutonCommandes != null ? boutonCommandes.gameObject : boutonReprendre.gameObject);
    }

    public void OuvrirOptions()
    {
        if (!enPause || panneauOptions == null || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        if (panneauPause != null) panneauPause.SetActive(false);
        panneauOptions.gameObject.SetActive(true);
        if (systemeEvenements != null && panneauOptions.PremiereOption != null)
            systemeEvenements.SetSelectedGameObject(panneauOptions.PremiereOption.gameObject);
    }

    public void FermerOptions()
    {
        if (!enPause || panneauOptions == null || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        panneauOptions.gameObject.SetActive(false);
        if (panneauPause != null) panneauPause.SetActive(true);
        if (systemeEvenements != null && boutonOptions != null)
            systemeEvenements.SetSelectedGameObject(boutonOptions.gameObject);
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
        if (!enPause || TransitionScene.EnCours) return;
        repriseDemandee = true;
    }

    // Garder le temps suspendu pendant tous les Update, y compris ceux des deux FighterInput.
    private void LateUpdate()
    {
        if (!repriseDemandee) return;
        repriseDemandee = false;
        enPause = false;
        Shader.SetGlobalFloat(TempsRefletPause, 0f);
        Time.timeScale = vitesseAvantPause;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        panneauPause.SetActive(false);
        voilePause.SetActive(false);
        if (listeCoups != null) listeCoups.gameObject.SetActive(false);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        if (panneauOptions != null) panneauOptions.gameObject.SetActive(false);
        affichageCombat.SetActive(true);
        if (systemeEvenements != null)
        {
            systemeEvenements.SetSelectedGameObject(null);
            systemeEvenements.sendNavigationEvents = false;
        }
    }

    public void RetourMenuPrincipal()
    {
        GetComponent<SceneNavigation>()?.LoadScene(ScenesJeu.MainMenu);
    }

    private void ActualiserLibelleMannequin()
    {
        if (texteMannequin != null && mannequin != null)
            texteMannequin.text = $"MANNEQUIN : {mannequin.LibelleComportement.ToUpperInvariant()}";
    }

    private void OnDisable()
    {
        if (!enPause) return;
        repriseDemandee = false;
        Shader.SetGlobalFloat(TempsRefletPause, 0f);
        enPause = false;
        Time.timeScale = 1f;
    }
}
