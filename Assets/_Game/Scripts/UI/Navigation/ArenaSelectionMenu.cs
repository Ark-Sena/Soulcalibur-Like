using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class ArenaSelectionMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text texteMode;
    [SerializeField] private InputActionReference actionRetour;

    [Header("Variantes d'armure (facultatif)")]
    [SerializeField] private TMP_Text texteVarianteJ1;
    [SerializeField] private Image pastilleVarianteJ1;
    [SerializeField] private TMP_Text texteVarianteJ2;
    [SerializeField] private Image pastilleVarianteJ2;

    private bool navigationEnCours;

    private void Start()
    {
        string mode = "Versus";
        if (GameModeSelection.ModeChoisi == GameMode.Training)
        {
            string comportement = GameModeSelection.ComportementChoisi switch
            {
                TrainingBehavior.Guard => "Garde",
                TrainingBehavior.Attack => "Attaque",
                _ => "Immobile"
            };
            mode = "Entraînement\n" + comportement;
        }
        texteMode.text = mode;
        ActualiserVariantes();
    }

    private void Update()
    {
        if (actionRetour.action.WasPerformedThisFrame())
            Retour();
    }

    public void ChangerVarianteJoueur1()
    {
        MenuAudio.JouerSon(TypeSonMenu.Curseur);
        GameModeSelection.VarianteJoueur1 = VarianteSuivante(GameModeSelection.VarianteJoueur1);
        ActualiserVariantes();
    }

    public void ChangerVarianteJoueur2()
    {
        MenuAudio.JouerSon(TypeSonMenu.Curseur);
        GameModeSelection.VarianteJoueur2 = VarianteSuivante(GameModeSelection.VarianteJoueur2);
        ActualiserVariantes();
    }

    public void ChoisirArene(Arena arene)
    {
        if (navigationEnCours) return;
        navigationEnCours = true;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        GameModeSelection.AreneChoisie = arene;
        SceneManager.LoadScene("Battle");
    }

    public void Retour()
    {
        if (navigationEnCours) return;
        navigationEnCours = true;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        SceneManager.LoadScene("ModeSelection");
    }

    private void ActualiserVariantes()
    {
        if (texteVarianteJ1 != null)
            texteVarianteJ1.text = $"Armure J1 : {GameModeSelection.NomVariante(GameModeSelection.VarianteJoueur1)}";
        if (pastilleVarianteJ1 != null)
            pastilleVarianteJ1.color = GameModeSelection.CouleurPastille(GameModeSelection.VarianteJoueur1);

        if (texteVarianteJ2 != null)
            texteVarianteJ2.text = $"Armure J2 : {GameModeSelection.NomVariante(GameModeSelection.VarianteJoueur2)}";
        if (pastilleVarianteJ2 != null)
            pastilleVarianteJ2.color = GameModeSelection.CouleurPastille(GameModeSelection.VarianteJoueur2);
    }

    private static VarianteArmure VarianteSuivante(VarianteArmure courante)
    {
        int total = System.Enum.GetValues(typeof(VarianteArmure)).Length;
        return (VarianteArmure)(((int)courante + 1) % total);
    }
}
