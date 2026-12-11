using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Affiche un récapitulatif lisible des commandes (Manette Xbox et Clavier J1/J2) depuis l'InputActionAsset.
[DisallowMultipleComponent]
public sealed class PanneauCommandes : MonoBehaviour
{
    [SerializeField] private InputActionAsset actionsEntree;
    [SerializeField] private TMP_Text texteXbox;
    [SerializeField] private TMP_Text texteClavier;
    [SerializeField] private TMP_Text texteBases;

    private void OnEnable() => ActualiserTextes();

    public void ActualiserTextes()
    {
        if (texteXbox != null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>MANETTE XBOX (J1 & J2)</b>");
            sb.AppendLine("Déplacement (8-Way Run) : Stick gauche / Croix");
            sb.AppendLine($"A - Horizontale : {LireTouche("Player", "Horizontal", "Gamepad", "B")}");
            sb.AppendLine($"B - Verticale : {LireTouche("Player", "Vertical", "Gamepad", "X")}");
            sb.AppendLine($"K - Coup de pied : {LireTouche("Player", "Kick", "Gamepad", "Y")}");
            sb.AppendLine($"G - Garde : {LireTouche("Player", "Guard", "Gamepad", "A / LT / RT")}");
            sb.AppendLine("Pause : Start");
            sb.Append("<size=85%>Valider : A / Entrée - Retour : B / Échap</size>");
            texteXbox.text = sb.ToString();
        }

        if (texteClavier != null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>CLAVIER (J1 / J2)</b>");
            sb.AppendLine("Déplacement : ZQSD (WASD)  /  Flèches");
            sb.AppendLine($"A - Horizontale : {LireTouche("Player", "Horizontal", "Keyboard&Mouse", "Z")}  /  {LireTouche("PlayerRed", "Horizontal", "Keyboard&Mouse", "Pavé 1")}");
            sb.AppendLine($"B - Verticale : {LireTouche("Player", "Vertical", "Keyboard&Mouse", "X")}  /  {LireTouche("PlayerRed", "Vertical", "Keyboard&Mouse", "Pavé 2")}");
            sb.AppendLine($"K - Coup de pied : {LireTouche("Player", "Kick", "Keyboard&Mouse", "C")}  /  {LireTouche("PlayerRed", "Kick", "Keyboard&Mouse", "Pavé 3")}");
            sb.AppendLine($"G - Garde : {LireTouche("Player", "Guard", "Keyboard&Mouse", "V")}  /  {LireTouche("PlayerRed", "Guard", "Keyboard&Mouse", "Pavé 0")}");
            sb.Append("Pause : Échap");
            texteClavier.text = sb.ToString();
        }

        if (texteBases != null)
        {
            texteBases.text =
                "<b>BASES SOULCALIBUR II</b>   " +
                "Garde basse : Bas + G (bloque Bas, esquive Haut)   -   " +
                "Projections : A+G ou B+G   -   " +
                "Déchoppe : A ou B   -   " +
                "Ukemi : G + Direction en chute";
        }
    }

    private string LireTouche(string mapNom, string actionNom, string groupe, string secours)
    {
        if (actionsEntree == null) return secours;
        InputActionMap map = actionsEntree.FindActionMap(mapNom, false);
        InputAction action = map?.FindAction(actionNom, false);
        if (action == null) return secours;

        string affichage = action.GetBindingDisplayString(
            InputBinding.DisplayStringOptions.DontIncludeInteractions, group: groupe);
        return string.IsNullOrWhiteSpace(affichage) ? secours : affichage;
    }
}
