using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ouvre et ferme les panneaux secondaires du menu principal.
[DisallowMultipleComponent]
public sealed class MenuPrincipalCommandes : MonoBehaviour
{
    [SerializeField] private GameObject panneauPrincipal;
    [SerializeField] private PanneauCommandes panneauCommandes;
    [SerializeField] private Button boutonCommandes;
    [SerializeField] private InputActionReference actionRetour;
    [SerializeField] private PanneauOptions panneauOptions;
    [SerializeField] private Button boutonOptions;

    private void Update()
    {
        if (TransitionScene.EnCours || actionRetour == null || !actionRetour.action.WasPerformedThisFrame()) return;
        if (panneauOptions != null && panneauOptions.gameObject.activeSelf)
            FermerOptions();
        else if (panneauCommandes != null && panneauCommandes.gameObject.activeSelf)
            FermerCommandes();
    }

    public void OuvrirCommandes()
    {
        if (panneauCommandes == null || TransitionScene.EnCours) return;
        MasquerMenu();
        panneauCommandes.Ouvrir();
    }

    public void FermerCommandes()
    {
        if (panneauCommandes == null) return;
        Fermer(panneauCommandes.gameObject, boutonCommandes);
    }

    public void OuvrirOptions()
    {
        if (panneauOptions == null || TransitionScene.EnCours) return;
        MasquerMenu();
        panneauOptions.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(panneauOptions.PremiereOption.gameObject);
    }

    public void FermerOptions()
    {
        if (panneauOptions == null) return;
        Fermer(panneauOptions.gameObject, boutonOptions);
    }

    private void MasquerMenu()
    {
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        if (panneauPrincipal != null) panneauPrincipal.SetActive(false);
    }

    private void Fermer(GameObject panneau, Button selection)
    {
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        panneau.SetActive(false);
        if (panneauPrincipal != null) panneauPrincipal.SetActive(true);
        if (selection != null)
            EventSystem.current?.SetSelectedGameObject(selection.gameObject);
    }
}
