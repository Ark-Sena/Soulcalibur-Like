using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ouvre et ferme le panneau d'aide aux commandes depuis le menu principal.
[DisallowMultipleComponent]
public sealed class MenuPrincipalCommandes : MonoBehaviour
{
    [SerializeField] private GameObject panneauPrincipal;
    [SerializeField] private PanneauCommandes panneauCommandes;
    [SerializeField] private Button boutonCommandes;
    [SerializeField] private Button boutonFermerCommandes;
    [SerializeField] private InputActionReference actionRetour;

    private void Update()
    {
        if (panneauCommandes == null || !panneauCommandes.gameObject.activeSelf) return;
        if (actionRetour != null && actionRetour.action.WasPerformedThisFrame())
            FermerCommandes();
    }

    public void OuvrirCommandes()
    {
        if (panneauCommandes == null) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        if (panneauPrincipal != null) panneauPrincipal.SetActive(false);
        panneauCommandes.gameObject.SetActive(true);
        panneauCommandes.ActualiserTextes();
        if (boutonFermerCommandes != null)
            EventSystem.current?.SetSelectedGameObject(boutonFermerCommandes.gameObject);
    }

    public void FermerCommandes()
    {
        if (panneauCommandes == null) return;
        MenuAudio.JouerSon(TypeSonMenu.Retour);
        panneauCommandes.gameObject.SetActive(false);
        if (panneauPrincipal != null) panneauPrincipal.SetActive(true);
        if (boutonCommandes != null)
            EventSystem.current?.SetSelectedGameObject(boutonCommandes.gameObject);
    }
}
