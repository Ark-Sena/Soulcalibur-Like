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
    private float vitesseAvantPause = 1f;
    public bool EnPause => enPause;

    private void Start()
    {
        if (boutonListeCoups != null)
            boutonListeCoups.gameObject.SetActive(true);

        bool training = GameModeSelection.ModeChoisi == GameMode.Training && mannequin != null;
        if (boutonMannequin != null)
            boutonMannequin.gameObject.SetActive(training);

        if (!training)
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
        bool pause = actionPause.action.WasPerformedThisFrame();
        bool retour = actionRetour.action.WasPerformedThisFrame();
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

    public void OuvrirPause()
    {
        if (enPause || gestionnaire.MatchTermine || TransitionScene.EnCours) return;
        vitesseAvantPause = Time.timeScale;
        debutPause = Time.unscaledTime;
        enPause = true;
        Time.timeScale = 0f;
        MenuAudio.JouerSon(TypeSonMenu.Pause);
        affichageCombat.SetActive(false);
        voilePause.SetActive(true);
        panneauPause.SetActive(true);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        if (panneauOptions != null) panneauOptions.gameObject.SetActive(false);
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
        panneauCommandes.Ouvrir();
    }

    public void FermerCommandes()
    {
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        if (panneauCommandes != null) panneauCommandes.gameObject.SetActive(false);
        panneauPause.SetActive(true);
        systemeEvenements.SetSelectedGameObject(boutonCommandes != null ? boutonCommandes.gameObject : boutonReprendre.gameObject);
    }

    public void OuvrirOptions()
    {
        if (!enPause || panneauOptions == null || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        panneauPause.SetActive(false);
        panneauOptions.gameObject.SetActive(true);
        systemeEvenements.SetSelectedGameObject(panneauOptions.PremiereOption.gameObject);
    }

    public void FermerOptions()
    {
        if (!enPause || panneauOptions == null || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        panneauOptions.gameObject.SetActive(false);
        panneauPause.SetActive(true);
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
        systemeEvenements.SetSelectedGameObject(null);
        systemeEvenements.sendNavigationEvents = false;
    }

    public void RetourMenuPrincipal()
    {
        GetComponent<SceneNavigation>().LoadScene("MainMenu");
    }

    private void ActualiserLibelleMannequin()
    {
        if (texteMannequin != null && mannequin != null)
            texteMannequin.text = $"MANNEQUIN : {mannequin.LibelleComportement.ToUpperInvariant()}";
    }

    private void OnDisable()
    {
        if (!enPause) return;
        Shader.SetGlobalFloat(TempsRefletPause, 0f);
        enPause = false;
        Time.timeScale = 1f;
    }
}
