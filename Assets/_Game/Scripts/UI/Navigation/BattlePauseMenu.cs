using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
[RequireComponent(typeof(SceneNavigation))]
public class BattlePauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panneauPause;
    [SerializeField] private Button boutonReprendre;
    [SerializeField] private EventSystem systemeEvenements;

    private bool enPause;
    private float vitesseAvantPause = 1f;

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.startButton.wasPressedThisFrame == true)
        {
            if (enPause) Reprendre();
            else OuvrirPause();
        }
    }

    public void OuvrirPause()
    {
        if (enPause) return;
        vitesseAvantPause = Time.timeScale;
        enPause = true;
        Time.timeScale = 0f;
        panneauPause.SetActive(true);
        systemeEvenements.sendNavigationEvents = true;
        systemeEvenements.SetSelectedGameObject(boutonReprendre.gameObject);
    }

    public void Reprendre()
    {
        if (!enPause) return;
        enPause = false;
        Time.timeScale = vitesseAvantPause;
        panneauPause.SetActive(false);
        systemeEvenements.SetSelectedGameObject(null);
        systemeEvenements.sendNavigationEvents = false;
    }

    public void RetourMenuPrincipal()
    {
        Reprendre();
        GetComponent<SceneNavigation>().LoadScene("MainMenu");
    }

    private void OnDisable()
    {
        if (enPause) Reprendre();
    }
}
