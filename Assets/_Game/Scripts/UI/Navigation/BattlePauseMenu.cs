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

    private bool enPause;
    private float vitesseAvantPause = 1f;

    private void Start()
    {
        boutonListeCoups.gameObject.SetActive(GameModeSelection.ModeChoisi == GameMode.Training);
    }

    private void Update()
    {
        bool pause = actionPause.action.WasPerformedThisFrame();
        bool retour = actionRetour.action.WasPerformedThisFrame();
        if (enPause && listeCoups.gameObject.activeSelf && retour)
            FermerListeCoups();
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
        affichageCombat.SetActive(false);
        panneauPause.SetActive(true);
        systemeEvenements.sendNavigationEvents = true;
        systemeEvenements.SetSelectedGameObject(boutonReprendre.gameObject);
    }

    public void OuvrirListeCoups()
    {
        if (!enPause || GameModeSelection.ModeChoisi != GameMode.Training) return;
        panneauPause.SetActive(false);
        listeCoups.gameObject.SetActive(true);
        listeCoups.Ouvrir();
    }

    public void FermerListeCoups()
    {
        listeCoups.gameObject.SetActive(false);
        panneauPause.SetActive(true);
        systemeEvenements.SetSelectedGameObject(boutonListeCoups.gameObject);
    }

    public void Reprendre()
    {
        if (!enPause) return;
        enPause = false;
        Time.timeScale = vitesseAvantPause;
        panneauPause.SetActive(false);
        listeCoups.gameObject.SetActive(false);
        affichageCombat.SetActive(true);
        systemeEvenements.SetSelectedGameObject(null);
        systemeEvenements.sendNavigationEvents = false;
    }

    public void RetourMenuPrincipal()
    {
        Reprendre();
        GetComponent<SceneNavigation>().LoadScene("MainMenu");
    }

    private void OnDisable()
    {
        if (enPause) Reprendre();
    }
}
