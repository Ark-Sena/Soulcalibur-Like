using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ArenaSelectionMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text texteMode;
    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private VueVersus presentationVersus;

    private void Start() => texteMode.text = SceneNavigation.LibelleMode("\n");

    private void Update()
    {
        if (actionRetour.action.WasPerformedThisFrame()) Retour();
    }

    public void ChoisirArene(Arena arene)
    {
        if (TransitionScene.EnCours || arene == null) return;
        bool versus = GameModeSelection.ModeChoisi == GameMode.Versus;
        GameModeSelection.AreneChoisie = arene;
        if (TransitionScene.Charger("Battle", versus ? presentationVersus : null, arene.NomArene))
            MenuAudio.JouerSon(TypeSonMenu.ConfirmerSelection);
    }

    public void Retour()
    {
        if (TransitionScene.Charger("CharacterSelection"))
            MenuAudio.JouerSon(TypeSonMenu.Retour);
    }
}
