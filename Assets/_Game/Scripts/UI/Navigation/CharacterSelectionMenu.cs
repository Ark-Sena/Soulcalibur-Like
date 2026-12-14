using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CharacterSelectionMenu : MonoBehaviour
{
    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private TMP_Text mode;
    [SerializeField] private TMP_Text titreJoueur2;
    [SerializeField] private GrilleArmures grille;
    [SerializeField] private FighterPaletteVisual apercuJoueur1;
    [SerializeField] private FighterPaletteVisual apercuJoueur2;

    [Header("Arcade")]
    [SerializeField] private ParcoursArcade parcoursArcade;
    [SerializeField] private VueVersus presentationVersus;

    [Header("Entrée des combattants")]
    [SerializeField] private RectTransform cadreJoueur1;
    [SerializeField] private RectTransform cadreJoueur2;
    [SerializeField, Min(0.05f)] private float dureeEntree = 0.55f;

    private void Start()
    {
        mode.text = SceneNavigation.LibelleMode("  -  ");
        titreJoueur2.text = GameModeSelection.ModeChoisi == GameMode.VsCpu
            ? $"CPU ({GameModeSelection.Difficulte.ToString().ToUpperInvariant()})"
            : SceneNavigation.RoleJoueur2;
        grille.Initialiser(titreJoueur2.text, ActualiserApercus);
        StartCoroutine(EntreeDuoUI.Glisser(cadreJoueur1, cadreJoueur2, 0f, dureeEntree));
    }

    private void ActualiserApercus()
    {
        apercuJoueur1.AppliquerVariante(GameModeSelection.VarianteJoueur1);
        apercuJoueur2.AppliquerVariante(GameModeSelection.VarianteJoueur2);
    }

    private void Update()
    {
        if (actionRetour != null && actionRetour.action != null && actionRetour.action.WasPerformedThisFrame()) Retour();
    }

    public void Confirmer()
    {
        if (TransitionScene.EnCours) return;
        if (GameModeSelection.ModeChoisi == GameMode.Arcade)
        {
            if (!GameModeSelection.LancerArcade(parcoursArcade)) return;
            if (!TransitionScene.Charger(ScenesJeu.Battle, presentationVersus, GameModeSelection.AreneChoisie.NomArene)) return;
        }
        else if (!TransitionScene.Charger(ScenesJeu.ArenaSelection)) return;

        MenuAudio.Instance?.ConfirmerPersonnage();
    }

    public void Retour()
    {
        if (TransitionScene.Charger(ScenesJeu.ModeSelection))
            MenuAudio.JouerSon(TypeSonMenu.Retour);
    }
}
