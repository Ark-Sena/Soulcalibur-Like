using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PanneauCommandes : MonoBehaviour
{
    [System.Serializable]
    private class Ligne
    {
        public TMP_Text action;
        public TMP_Text joueur1;
        public TMP_Text joueur2;
    }

    [SerializeField] private InputActionAsset actionsEntree;
    [SerializeField] private Button[] onglets;
    [SerializeField] private Sprite ongletActif;
    [SerializeField] private Sprite ongletInactif;
    [SerializeField] private Button retour;
    [SerializeField] private Ligne[] lignes;

    private int page;

    public void Ouvrir()
    {
        gameObject.SetActive(true);
        Afficher(0);
        EventSystem.current.SetSelectedGameObject(onglets[0].gameObject);
    }

    // Les boutons gèrent les directions, la répétition et le clic via l'EventSystem.
    private void LateUpdate()
    {
        GameObject selection = EventSystem.current.currentSelectedGameObject;
        for (int i = 0; i < onglets.Length; i++)
        {
            if (i != page && onglets[i].gameObject == selection)
            {
                MenuAudio.JouerSon(TypeSonMenu.ChangementPage);
                Afficher(i);
                return;
            }
        }
    }

    private void Afficher(int index)
    {
        page = index;
        for (int i = 0; i < onglets.Length; i++)
            onglets[i].GetComponent<Image>().sprite = i == page ? ongletActif : ongletInactif;

        Navigation navigation = retour.navigation;
        navigation.selectOnUp = navigation.selectOnDown = onglets[page];
        navigation.selectOnLeft = onglets[page].navigation.selectOnLeft;
        navigation.selectOnRight = onglets[page].navigation.selectOnRight;
        retour.navigation = navigation;

        if (page == 2)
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
            Ecrire(ligne, nom, Touche("Player", action, "Gamepad"));
        else
            Ecrire(ligne, nom, Touche("Player", action, "Keyboard&Mouse"),
                Touche("PlayerRed", action, "Keyboard&Mouse"));
    }

    private string Touche(string joueur, string action, string groupe)
    {
        string carte = action == "Pause" ? "UI" : joueur;
        string touche = actionsEntree.FindAction($"{carte}/{action}", true)
            .GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions, group: groupe);
        if (string.IsNullOrWhiteSpace(touche)) return "-";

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
        Ligne ligne = lignes[index];
        ligne.action.text = action;
        ligne.joueur1.text = valeur;
        ligne.joueur2.gameObject.SetActive(seconde != null);
        ligne.joueur2.text = seconde ?? string.Empty;
        ligne.joueur1.rectTransform.anchorMax = new Vector2(seconde == null ? 0.98f : 0.67f, 1f);
    }
}
