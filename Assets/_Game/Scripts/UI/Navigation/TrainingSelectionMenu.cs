using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TrainingSelectionMenu : MonoBehaviour
{
    private const float DecalageTransition = 48f;

    [SerializeField] private GameObject choixModes;
    [SerializeField] private GameObject choixTraining;
    [SerializeField] private GameObject boutonTraining;
    [SerializeField] private GameObject boutonIdle;
    [SerializeField] private SceneNavigation navigation;
    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private TMP_Text aide;
    [SerializeField, Min(0.05f)] private float dureeTransition = 0.24f;

    private bool enTransition;

    private void Update()
    {
        if (enTransition || TransitionScene.EnCours || actionRetour == null || actionRetour.action == null ||
            !actionRetour.action.WasPerformedThisFrame()) return;
        if (choixTraining != null && choixTraining.activeSelf)
        {
            RetourModes();
        }
        else if (TransitionScene.Charger(ScenesJeu.MainMenu))
        {
            MenuAudio.JouerSon(TypeSonMenu.Retour);
        }
    }

    public void AfficherTraining()
    {
        if (enTransition || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        StartCoroutine(AfficherChoix(true));
    }

    public void RetourModes()
    {
        if (enTransition || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        StartCoroutine(AfficherChoix(false));
    }

    private IEnumerator AfficherChoix(bool entrainement)
    {
        enTransition = true;
        CanvasGroup sortant = (entrainement ? choixModes : choixTraining).GetComponent<CanvasGroup>();
        CanvasGroup entrant = (entrainement ? choixTraining : choixModes).GetComponent<CanvasGroup>();
        float sens = entrainement ? 1f : -1f;
        yield return Animer(sortant, false, sens);
        sortant.gameObject.SetActive(false);
        aide.text = entrainement ? "Choisissez le comportement du mannequin." : "Choisissez votre mode de jeu.";
        entrant.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(entrainement ? boutonIdle : boutonTraining);
        yield return Animer(entrant, true, sens);
        enTransition = false;
    }

    private IEnumerator Animer(CanvasGroup groupe, bool entree, float sens)
    {
        groupe.interactable = false;
        groupe.blocksRaycasts = false;
        RectTransform cadre = (RectTransform)groupe.transform;
        float debut = Time.unscaledTime;
        float progression = 0f;
        while (progression < 1f)
        {
            progression = Mathf.Clamp01((Time.unscaledTime - debut) / (dureeTransition * 0.5f));
            float t = Mathf.SmoothStep(0f, 1f, progression);
            groupe.alpha = entree ? t : 1f - t;
            cadre.anchoredPosition = Vector2.right * (sens * DecalageTransition * (entree ? 1f - t : -t));
            yield return null;
        }
        groupe.interactable = entree;
        groupe.blocksRaycasts = entree;
    }

    public void LancerIdle() => navigation.LancerTraining(TrainingBehavior.Idle);
    public void LancerGuard() => navigation.LancerTraining(TrainingBehavior.Guard);
    public void LancerAttack() => navigation.LancerTraining(TrainingBehavior.Attack);
}
