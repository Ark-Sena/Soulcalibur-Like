using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class AccueilMenuPrincipal : MonoBehaviour
{
    private const float OpaciteMoyenneInvitation = 0.78f;
    private const float AmplitudeInvitation = 0.22f;
    private const float VitessePulsationInvitation = 3.6f;

    [SerializeField] private InputAction accederMenu;
    [SerializeField] private CanvasGroup invitation;
    [SerializeField] private CanvasGroup boutons;
    [SerializeField] private Button jouer;
    [SerializeField, Min(0.05f)] private float dureeApparition = 0.32f;

    private static bool accueilValide;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void NouvelleSession() => accueilValide = false;

    private void Awake()
    {
        GameModeSelection.Reinitialiser();
        invitation.gameObject.SetActive(!accueilValide);
        boutons.gameObject.SetActive(accueilValide);
        if (!accueilValide) accederMenu.Enable();
    }

    private void Start()
    {
        if (accueilValide)
        {
            EventSystem.current?.SetSelectedGameObject(jouer.gameObject);
            enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (accueilValide) return;

        invitation.alpha = OpaciteMoyenneInvitation + AmplitudeInvitation * Mathf.Cos(Time.unscaledTime * VitessePulsationInvitation);
        if (!accederMenu.WasPerformedThisFrame()) return;

        // Le module UI a déjà traité cet appui. Il ne doit pas valider aussi « Jouer ».
        accueilValide = true;
        accederMenu.Disable();
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        invitation.gameObject.SetActive(false);
        boutons.alpha = 0f;
        boutons.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(jouer.gameObject);
        StartCoroutine(AfficherBoutons());
    }

    private IEnumerator AfficherBoutons()
    {
        float debut = Time.unscaledTime;
        while (boutons.alpha < 1f)
        {
            boutons.alpha = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - debut) / dureeApparition);
            yield return null;
        }
        enabled = false;
    }

    private void OnDestroy()
    {
        accederMenu.Disable();
        accederMenu.Dispose();
    }
}
