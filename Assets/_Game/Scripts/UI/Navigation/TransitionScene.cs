using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TransitionScene : MonoBehaviour
{
    private const float DureeFondu = 0.20f;
    private const float DureeVersus = 1.80f;
    private const float DureeFonduJingle = 0.18f;
    private const float VolumeJingleVersus = 0.65f;
    private const double DelaiAudioVersusDsp = 0.04;
    private const int OrdreAffichageTransition = 32000;
    private static readonly Vector2 ResolutionReference = new Vector2(1920f, 1080f);

    private static TransitionScene instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReinitialiserSession() => instance = null;
    private CanvasGroup fondu;
    private Image voile;
    private AudioSource bruitTransition;
    private AudioSource musiqueVersus;
    private EventSystem systemeBloque;
    private bool navigationAvant;
    private bool enCours;

    public static bool EnCours => instance != null && instance.enCours;

    public static bool Charger(string scene, VueVersus presentation = null, string nomArene = null)
    {
        if (EnCours || !Application.CanStreamedLevelBeLoaded(scene)) return false;
        if (instance == null)
            instance = new GameObject(nameof(TransitionScene), typeof(RectTransform)).AddComponent<TransitionScene>();

        instance.enCours = true;
        instance.StartCoroutine(instance.ChangerScene(scene, presentation, nomArene));
        return true;
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = OrdreAffichageTransition;
        var echelle = gameObject.AddComponent<CanvasScaler>();
        echelle.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        echelle.referenceResolution = ResolutionReference;
        echelle.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        var objetVoile = new GameObject("Fondu", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var rect = (RectTransform)objetVoile.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        fondu = objetVoile.GetComponent<CanvasGroup>();
        fondu.alpha = 0f;
        voile = objetVoile.GetComponent<Image>();
        voile.color = Color.black;
        voile.raycastTarget = false;

        bruitTransition = CreerSource();
        musiqueVersus = CreerSource();
    }

    private AudioSource CreerSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true;
        return source;
    }

    private IEnumerator ChangerScene(string scene, VueVersus presentation, string nomArene)
    {
        voile.raycastTarget = true;
        BloquerNavigation();
        VueVersus vue = null;
        try
        {
            yield return AnimerFondu(1f);
            if (presentation != null)
            {
                vue = Instantiate(presentation, transform);
                vue.transform.SetAsFirstSibling();
                vue.Afficher(nomArene);
                yield return PresenterVersus();
                Destroy(vue.gameObject);
                vue = null;
            }

            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(scene);
            Time.timeScale = 1f;
            BloquerNavigation();
            yield return AnimerFondu(0f);
        }
        finally
        {
            if (vue != null) Destroy(vue.gameObject);
            bruitTransition.Stop();
            musiqueVersus.Stop();
            MenuAudio.Instance?.AttenuerMusique(1f);
            RestaurerNavigation();
            fondu.alpha = 0f;
            voile.raycastTarget = false;
            enCours = false;
        }
    }

    private IEnumerator PresenterVersus()
    {
        MenuAudio menu = MenuAudio.Instance;
        menu?.AttenuerMusique(0f);
        BanqueAudioCombat banque = menu != null ? menu.Banque : null;
        if (banque != null)
        {
            double instant = AudioSettings.dspTime + DelaiAudioVersusDsp;
            AudioClip bruit = banque.uiTransitionApresSelection;
            if (bruit != null)
            {
                bruitTransition.clip = bruit;
                bruitTransition.volume = banque.volumeMenus;
                bruitTransition.PlayScheduled(instant);
                instant += (double)bruit.samples / bruit.frequency;
            }
            if (banque.jingleVersus != null)
            {
                musiqueVersus.clip = banque.jingleVersus;
                musiqueVersus.volume = VolumeJingleVersus;
                musiqueVersus.PlayScheduled(instant);
            }
        }

        float fin = Time.unscaledTime + DureeVersus;
        yield return AnimerFondu(0f);
        while (Time.unscaledTime < fin)
        {
            musiqueVersus.volume = VolumeJingleVersus * Mathf.Clamp01((fin - Time.unscaledTime) / DureeFonduJingle);
            yield return null;
        }
        bruitTransition.Stop();
        musiqueVersus.Stop();
        yield return AnimerFondu(1f);
    }

    private IEnumerator AnimerFondu(float cible)
    {
        float alphaDepart = fondu.alpha;
        float tempsDepart = Time.unscaledTime;
        while (Time.unscaledTime < tempsDepart + DureeFondu)
        {
            float progression = (Time.unscaledTime - tempsDepart) / DureeFondu;
            fondu.alpha = Mathf.SmoothStep(alphaDepart, cible, progression);
            yield return null;
        }
        fondu.alpha = cible;
    }

    private void BloquerNavigation()
    {
        RestaurerNavigation();
        systemeBloque = EventSystem.current;
        if (systemeBloque == null) return;
        navigationAvant = systemeBloque.sendNavigationEvents;
        systemeBloque.sendNavigationEvents = false;
    }

    private void RestaurerNavigation()
    {
        if (systemeBloque != null)
            systemeBloque.sendNavigationEvents = navigationAvant;
        systemeBloque = null;
    }
}
