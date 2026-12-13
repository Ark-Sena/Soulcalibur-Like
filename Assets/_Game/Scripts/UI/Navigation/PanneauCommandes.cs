using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-10)]
[DisallowMultipleComponent]
public sealed class PanneauCommandes : MonoBehaviour
{
    private const float AncreColonneUnique = 0.98f;
    private const float AncreColonneDouble = 0.67f;
    private const int PageBasesCombat = 2;

    [Serializable]
    private struct Ligne
    {
        public TMP_Text action;
        public TMP_Text joueur1;
        public TMP_Text joueur2;
    }

    [SerializeField] private InputActionAsset actionsEntree;
    [SerializeField] private Button[] onglets;
    [SerializeField] private Sprite ongletActif;
    [SerializeField] private Sprite ongletInactif;
    [SerializeField] private Ligne[] lignes;
    [SerializeField] private Button retour;

    private int page;

    public InputActionAsset ActionsEntree => actionsEntree;

    public void Ouvrir()
    {
        gameObject.SetActive(true);
        Afficher(0);
        if (onglets != null && onglets.Length > 0 && onglets[0] != null)
            EventSystem.current?.SetSelectedGameObject(onglets[0].gameObject);
    }

    // Détecté avant MenuAudio/BattleAudio pour remplacer le son de curseur par un seul son d'onglet.
    private void Update()
    {
        EventSystem systeme = EventSystem.current;
        if (systeme == null || onglets == null) return;
        GameObject selection = systeme.currentSelectedGameObject;
        for (int i = 0; i < onglets.Length; i++)
        {
            if (i != page && onglets[i] != null && onglets[i].gameObject == selection)
            {
                MenuAudio.IgnorerCurseurCetteFrame();
                MenuAudio.JouerSon(TypeSonMenu.ChangementPage);
                Afficher(i);
                return;
            }
        }
    }

    private void Afficher(int index)
    {
        if (onglets == null || onglets.Length == 0) return;
        page = Mathf.Clamp(index, 0, onglets.Length - 1);
        for (int i = 0; i < onglets.Length; i++)
            if (onglets[i] != null && onglets[i].image != null)
                onglets[i].image.sprite = i == page ? ongletActif : ongletInactif;

        if (retour != null && onglets[page] != null)
        {
            Navigation navigation = retour.navigation;
            navigation.selectOnUp = navigation.selectOnDown = onglets[page];
            navigation.selectOnLeft = onglets[page].navigation.selectOnLeft;
            navigation.selectOnRight = onglets[page].navigation.selectOnRight;
            retour.navigation = navigation;
        }

        if (page == PageBasesCombat)
        {
            Ecrire(0, "Situation", "Commande");
            Ecrire(1, "Garde haute", "G  -  Bloque les coups hauts et moyens");
            Ecrire(2, "Garde basse", "Bas + G  -  Bloque les coups bas");
            Ecrire(3, "Esquive", "Accroupissez-vous sous un coup haut");
            Ecrire(4, "Projection", "A + G ou B + G");
            Ecrire(5, "Déchoppe", "A ou B selon la projection");
            Ecrire(6, "Ukemi", "G + direction pendant la chute");
            return;
        }

        Ecrire(0, "Action", page == 0 ? "Manette J1 et J2" : "Clavier J1", page == 0 ? null : "Clavier J2");
        Commande(1, "Déplacement", "Move");
        Commande(2, "A  -  Horizontale", "Horizontal");
        Commande(3, "B  -  Verticale", "Vertical");
        Commande(4, "K  -  Coup de pied", "Kick");
        Commande(5, "G  -  Garde", "Guard");
        Commande(6, "Pause", "Pause");
    }

    private void Commande(int ligne, string nom, string action)
    {
        if (page == 0)
            Ecrire(ligne, nom, FormaterTouche(actionsEntree, "Player", action, "Gamepad"));
        else
            Ecrire(ligne, nom, FormaterTouche(actionsEntree, "Player", action, "Keyboard&Mouse"),
                FormaterTouche(actionsEntree, "PlayerRed", action, "Keyboard&Mouse"));
    }

    public static string FormaterTouche(InputActionAsset actions, string joueur, string action, string groupe, bool compact = false)
    {
        if (actions == null) return "-";
        string carte = action == "Pause" ? "UI" : joueur;
        InputAction entree = actions.FindAction($"{carte}/{action}", false);
        if (entree == null) return "-";

        string touche = entree.GetBindingDisplayString(
            InputBinding.DisplayStringOptions.DontIncludeInteractions, group: groupe);
        if (string.IsNullOrWhiteSpace(touche)) return "-";

        if (compact)
            return touche.Replace(" | ", ",").Replace("Num ", "Pavé ");

        return touche switch
        {
            "Up/Left/Down/Right" => "Flèches",
            "Esc" or "Escape" => "Échap",
            _ => touche.Replace(" | ", " / ").Replace("LS", "Stick gauche")
                .Replace("D-Pad", "Croix").Replace("Num ", "Pavé ")
        };
    }

    private void Ecrire(int index, string action, string valeur, string seconde = null)
    {
        if (lignes == null || index < 0 || index >= lignes.Length) return;
        Ligne ligne = lignes[index];
        if (ligne.action != null) ligne.action.text = action;
        if (ligne.joueur1 != null)
        {
            ligne.joueur1.text = valeur;
            ligne.joueur1.rectTransform.anchorMax = new Vector2(seconde == null ? AncreColonneUnique : AncreColonneDouble, 1f);
        }
        if (ligne.joueur2 != null)
        {
            ligne.joueur2.gameObject.SetActive(seconde != null);
            ligne.joueur2.text = seconde ?? string.Empty;
        }
    }
}
