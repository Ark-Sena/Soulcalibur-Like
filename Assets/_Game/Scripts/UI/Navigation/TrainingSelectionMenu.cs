using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TrainingSelectionMenu : MonoBehaviour
{
    [SerializeField] private GameObject choixModes;
    [SerializeField] private GameObject choixTraining;
    [SerializeField] private GameObject boutonTraining;
    [SerializeField] private GameObject boutonIdle;
    [SerializeField] private SceneNavigation navigation;
    [SerializeField] private InputActionReference actionRetour;

    private void Update()
    {
        if (!actionRetour.action.WasPerformedThisFrame()) return;
        if (choixTraining.activeSelf)
        {
            RetourModes();
        }
        else
        {
            MenuAudio.JouerSon(TypeSonMenu.Retour);
            navigation.LoadScene("MainMenu");
        }
    }

    public void AfficherTraining()
    {
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        AfficherChoix(true);
    }

    public void RetourModes()
    {
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        AfficherChoix(false);
    }

    private void AfficherChoix(bool entrainement)
    {
        choixModes.SetActive(!entrainement);
        choixTraining.SetActive(entrainement);
        EventSystem.current?.SetSelectedGameObject(entrainement ? boutonIdle : boutonTraining);
    }

    public void LancerIdle() => navigation.LancerTraining(TrainingBehavior.Idle);
    public void LancerGuard() => navigation.LancerTraining(TrainingBehavior.Guard);
    public void LancerAttack() => navigation.LancerTraining(TrainingBehavior.Attack);
}
