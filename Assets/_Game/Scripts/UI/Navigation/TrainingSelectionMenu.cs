using UnityEngine;
using UnityEngine.EventSystems;

public class TrainingSelectionMenu : MonoBehaviour
{
    [SerializeField] private GameObject choixModes;
    [SerializeField] private GameObject choixTraining;
    [SerializeField] private GameObject boutonTraining;
    [SerializeField] private GameObject boutonIdle;
    [SerializeField] private SceneNavigation navigation;

    public void AfficherTraining() => AfficherChoix(true);

    public void RetourModes() => AfficherChoix(false);

    private void AfficherChoix(bool entrainement)
    {
        choixModes.SetActive(!entrainement);
        choixTraining.SetActive(entrainement);
        EventSystem.current?.SetSelectedGameObject(entrainement ? boutonIdle : boutonTraining);
    }

    public void LancerIdle() => Lancer(TrainingBehavior.Idle);
    public void LancerGuard() => Lancer(TrainingBehavior.Guard);
    public void LancerAttack() => Lancer(TrainingBehavior.Attack);

    private void Lancer(TrainingBehavior comportement)
    {
        navigation.LancerTraining(comportement);
    }
}
