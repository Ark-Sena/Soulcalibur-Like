using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PanneauOptions : MonoBehaviour
{
    [SerializeField] private TMP_Text valeurFps;
    [SerializeField] private TMP_Text valeurVSync;
    [SerializeField] private TMP_Text valeurVibrations;
    [SerializeField] private TMP_Text informationVSync;
    [SerializeField] private Button premiereOption;
    [SerializeField] private CanvasGroup ligneFps;
    [SerializeField] private Button boutonVSync;
    [SerializeField] private Button boutonRetour;

    public Button PremiereOption => ParametresJeu.VSync ? boutonVSync : premiereOption;

    private void OnEnable() => Actualiser();

    public void ChangerLimiteFps()
    {
        if (ParametresJeu.VSync) return;

        int suivante = ParametresJeu.LimiteFps switch
        {
            60 => 120,
            120 => 144,
            144 => -1,
            _ => 60
        };
        ParametresJeu.DefinirLimiteFps(suivante);
        Confirmer();
    }

    public void ChangerVSync()
    {
        ParametresJeu.DefinirVSync(!ParametresJeu.VSync);
        Confirmer();
    }

    public void ChangerVibrations()
    {
        ParametresJeu.DefinirVibrations(!ParametresJeu.Vibrations);
        Confirmer();
    }

    private void Confirmer()
    {
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        Actualiser();
    }

    private void Actualiser()
    {
        bool vsync = ParametresJeu.VSync;
        premiereOption.interactable = !vsync;
        // Un clic sur la ligne grisée doit laisser le focus sur l'option courante.
        ligneFps.blocksRaycasts = !vsync;
        ligneFps.alpha = vsync ? 0.48f : 1f;
        informationVSync.text = vsync
            ? "Désactivez la VSync pour régler la limite FPS."
            : "La limite FPS s'applique quand la VSync est désactivée.";

        Navigation navigationVSync = boutonVSync.navigation;
        navigationVSync.selectOnUp = vsync ? boutonRetour : premiereOption;
        boutonVSync.navigation = navigationVSync;

        Navigation navigationRetour = boutonRetour.navigation;
        navigationRetour.selectOnDown = PremiereOption;
        boutonRetour.navigation = navigationRetour;

        valeurFps.text = ParametresJeu.LimiteFps < 0 ? "Illimité" : $"{ParametresJeu.LimiteFps} FPS";
        valeurVSync.text = vsync ? "Activée" : "Désactivée";
        valeurVibrations.text = ParametresJeu.Vibrations ? "Activées" : "Désactivées";
    }
}
