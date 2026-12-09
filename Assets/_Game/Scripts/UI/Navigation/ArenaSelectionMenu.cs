using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class ArenaSelectionMenu : MonoBehaviour
{
    [SerializeField] private TMPro.TMP_Text texteMode;
    [SerializeField] private InputActionReference actionRetour;
    private bool navigationEnCours;

    private void Start()
    {
        string mode = "Versus";
        if (GameModeSelection.ModeChoisi == GameMode.Training)
        {
            string comportement = GameModeSelection.ComportementChoisi switch
            {
                TrainingBehavior.Guard => "Garde",
                TrainingBehavior.Attack => "Attaque",
                _ => "Immobile"
            };
            mode = "Entraînement\n" + comportement;
        }
        texteMode.text = mode;
    }

    private void Update()
    {
        if (actionRetour.action.WasPerformedThisFrame())
            Retour();
    }

    public void ChoisirArene(Arena arene)
    {
        if (navigationEnCours) return;
        navigationEnCours = true;
        GameModeSelection.AreneChoisie = arene;
        SceneManager.LoadScene("Battle");
    }

    public void Retour()
    {
        if (navigationEnCours) return;
        navigationEnCours = true;
        SceneManager.LoadScene("ModeSelection");
    }
}
