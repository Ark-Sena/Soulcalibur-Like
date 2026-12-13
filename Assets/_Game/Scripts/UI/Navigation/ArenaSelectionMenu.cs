using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ArenaSelectionMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text texteMode;
    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private VueVersus presentationVersus;

    private void Start()
    {
        if (texteMode != null) texteMode.text = SceneNavigation.LibelleMode("\n");
    }

    private void Update()
    {
        if (actionRetour != null && actionRetour.action != null && actionRetour.action.WasPerformedThisFrame()) Retour();
    }

    public void ChoisirArene(Arena arene)
    {
        if (TransitionScene.EnCours || arene == null) return;
        GameModeSelection.AreneChoisie = arene;
        if (TransitionScene.Charger(ScenesJeu.Battle, presentationVersus, arene.NomArene))
            MenuAudio.JouerSon(TypeSonMenu.ConfirmerSelection);
    }

    public void Retour()
    {
        if (TransitionScene.Charger(ScenesJeu.CharacterSelection))
            MenuAudio.JouerSon(TypeSonMenu.Retour);
    }
}
