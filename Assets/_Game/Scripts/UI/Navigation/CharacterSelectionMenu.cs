using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class CharacterSelectionMenu : MonoBehaviour
{
    private static readonly int NombreVariantes = Enum.GetValues(typeof(VarianteArmure)).Length;

    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private TMP_Text mode;
    [SerializeField] private TMP_Text titreJoueur2;
    [SerializeField] private TMP_Text couleursIdentiques;
    [SerializeField] private TMP_Text varianteJoueur1;
    [SerializeField] private TMP_Text varianteJoueur2;
    [SerializeField] private Image pastilleJoueur1;
    [SerializeField] private Image pastilleJoueur2;
    [SerializeField] private FighterPaletteVisual apercuJoueur1;
    [SerializeField] private FighterPaletteVisual apercuJoueur2;

    [Header("Arcade")]
    [SerializeField] private ParcoursArcade parcoursArcade;
    [SerializeField] private VueVersus presentationVersus;
    [SerializeField] private Button precedenteJoueur1;
    [SerializeField] private Button suivanteJoueur1;
    [SerializeField] private Button[] flechesJoueur2;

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
        if (GameModeSelection.ModeChoisi == GameMode.Arcade) ConfigurerChoixSolo();
        Actualiser();
        StartCoroutine(EntreeDuoUI.Glisser(cadreJoueur1, cadreJoueur2, 0f, dureeEntree));
    }

    private void ConfigurerChoixSolo()
    {
        foreach (Button fleche in flechesJoueur2)
            fleche.gameObject.SetActive(false);

        // En navigation explicite, masquer une flèche ne détourne pas les liens vers elle.
        foreach (Button bouton in GetComponentsInChildren<Button>(true))
        {
            Navigation navigation = bouton.navigation;
            if (Array.IndexOf(flechesJoueur2, navigation.selectOnRight) >= 0) navigation.selectOnRight = precedenteJoueur1;
            if (Array.IndexOf(flechesJoueur2, navigation.selectOnLeft) >= 0) navigation.selectOnLeft = suivanteJoueur1;
            if (Array.IndexOf(flechesJoueur2, navigation.selectOnDown) >= 0) navigation.selectOnDown = suivanteJoueur1;
            bouton.navigation = navigation;
        }
    }

    private void Update()
    {
        if (actionRetour != null && actionRetour.action != null && actionRetour.action.WasPerformedThisFrame()) Retour();
    }

    public void PrecedenteJoueur1() => ChangerVariante(false, -1);
    public void SuivanteJoueur1() => ChangerVariante(false, 1);
    public void PrecedenteJoueur2() => ChangerVariante(true, -1);
    public void SuivanteJoueur2() => ChangerVariante(true, 1);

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

    private void ChangerVariante(bool joueur2, int pas)
    {
        if (TransitionScene.EnCours) return;
        VarianteArmure courante = joueur2 ? GameModeSelection.VarianteJoueur2 : GameModeSelection.VarianteJoueur1;
        VarianteArmure nouvelle = (VarianteArmure)(((int)courante + NombreVariantes + pas) % NombreVariantes);
        if (joueur2) GameModeSelection.VarianteJoueur2 = nouvelle;
        else GameModeSelection.VarianteJoueur1 = nouvelle;
        MenuAudio.JouerSon(TypeSonMenu.ChangerCostume);
        Actualiser();
    }

    private void Actualiser()
    {
        if (GameModeSelection.ModeChoisi == GameMode.Arcade)
            GameModeSelection.AjusterArmureArcade();
        VarianteArmure j1 = GameModeSelection.VarianteJoueur1;
        VarianteArmure j2 = GameModeSelection.VarianteJoueur2;
        varianteJoueur1.text = GameModeSelection.NomVariante(j1);
        varianteJoueur2.text = GameModeSelection.NomVariante(j2);
        pastilleJoueur1.color = GameModeSelection.CouleurPastille(j1);
        pastilleJoueur2.color = GameModeSelection.CouleurPastille(j2);
        couleursIdentiques.enabled = j1 == j2;
        apercuJoueur1.AppliquerVariante(j1);
        apercuJoueur2.AppliquerVariante(j2);
    }
}
