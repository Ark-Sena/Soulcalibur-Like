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
    [SerializeField] private GameObject choixCpu;
    [SerializeField] private GameObject boutonCpu;
    [SerializeField] private GameObject boutonFacile;
    [SerializeField] private ProfilIA profilFacile;
    [SerializeField] private ProfilIA profilNormal;
    [SerializeField] private ProfilIA profilDifficile;
    [SerializeField] private SceneNavigation navigation;
    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private TMP_Text aide;
    [SerializeField, Min(0.05f)] private float dureeTransition = 0.24f;

    private bool enTransition;

    private void Update()
    {
        if (enTransition || TransitionScene.EnCours || actionRetour == null || actionRetour.action == null ||
            !actionRetour.action.WasPerformedThisFrame()) return;
        if (!choixModes.activeSelf)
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
        ChangerPanneau(choixModes, choixTraining, boutonIdle, "Choisissez le comportement du mannequin.");
    }

    public void AfficherCpu()
    {
        ChangerPanneau(choixModes, choixCpu, boutonFacile, "Choisissez la difficulté du CPU.");
    }

    public void RetourModes()
    {
        bool cpu = choixCpu.activeSelf;
        ChangerPanneau(cpu ? choixCpu : choixTraining, choixModes, cpu ? boutonCpu : boutonTraining,
            "Choisissez votre mode de jeu.");
    }

    private void ChangerPanneau(GameObject sortant, GameObject entrant, GameObject selection, string message)
    {
        if (enTransition || TransitionScene.EnCours) return;
        MenuAudio.JouerSon(entrant == choixModes ? TypeSonMenu.Retour : TypeSonMenu.Valider);
        StartCoroutine(AfficherChoix(sortant, entrant, selection, message));
    }

    private IEnumerator AfficherChoix(GameObject sortant, GameObject entrant, GameObject selection, string message)
    {
        enTransition = true;
        float sens = entrant == choixModes ? -1f : 1f;
        yield return Animer(sortant.GetComponent<CanvasGroup>(), false, sens);
        sortant.SetActive(false);
        aide.text = message;
        entrant.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(selection);
        yield return Animer(entrant.GetComponent<CanvasGroup>(), true, sens);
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
    public void LancerFacile() => navigation.LancerVsCpu(DifficulteIA.Facile, profilFacile);
    public void LancerNormal() => navigation.LancerVsCpu(DifficulteIA.Normal, profilNormal);
    public void LancerDifficile() => navigation.LancerVsCpu(DifficulteIA.Difficile, profilDifficile);
}
