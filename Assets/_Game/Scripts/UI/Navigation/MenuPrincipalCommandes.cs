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
    [SerializeField] private Button boutonFermerCommandes;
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
        Ouvrir(panneauCommandes.gameObject, boutonFermerCommandes);
        panneauCommandes.ActualiserTextes();
    }

    public void FermerCommandes()
    {
        if (panneauCommandes == null) return;
        Fermer(panneauCommandes.gameObject, boutonCommandes);
    }

    public void OuvrirOptions()
    {
        if (panneauOptions == null || TransitionScene.EnCours) return;
        Ouvrir(panneauOptions.gameObject, panneauOptions.PremiereOption);
    }

    public void FermerOptions()
    {
        if (panneauOptions == null) return;
        Fermer(panneauOptions.gameObject, boutonOptions);
    }

    private void Ouvrir(GameObject panneau, Button selection)
    {
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        if (panneauPrincipal != null) panneauPrincipal.SetActive(false);
        panneau.SetActive(true);
        if (selection != null)
            EventSystem.current?.SetSelectedGameObject(selection.gameObject);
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
