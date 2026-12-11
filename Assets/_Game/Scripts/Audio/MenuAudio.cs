using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public enum TypeSonMenu
{
    Curseur,
    Valider,
    Retour,
    Pause,
    ChangementPage,
    Transition
}

// Gère la musique continue des menus et les sons de navigation UI.
[DisallowMultipleComponent]
public sealed class MenuAudio : MonoBehaviour
{
    private static MenuAudio instance;

    [SerializeField] private BanqueAudioCombat banque;

    private LecteurMusiqueBoucle lecteurMusique;
    private AudioSource sourceUi;
    private GameObject derniereSelection;
    private bool ignorerProchaineSelection = true;

    public static MenuAudio Instance => instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            if (instance.banque == null && banque != null)
                instance.banque = banque;
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        lecteurMusique = gameObject.AddComponent<LecteurMusiqueBoucle>();
        sourceUi = gameObject.AddComponent<AudioSource>();
        sourceUi.playOnAwake = false;
        sourceUi.spatialBlend = 0f;
        sourceUi.ignoreListenerPause = true;

        SceneManager.sceneLoaded += SurSceneChargee;
        ActualiserMusiquePourScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= SurSceneChargee;
            instance = null;
        }
    }

    private void SurSceneChargee(Scene scene, LoadSceneMode mode)
    {
        derniereSelection = null;
        ignorerProchaineSelection = true;
        ActualiserMusiquePourScene(scene.name);
    }

    private void ActualiserMusiquePourScene(string nomScene)
    {
        if (banque == null) return;
        if (nomScene == "Battle")
            lecteurMusique.Arreter();
        else
            lecteurMusique.Jouer(banque.musiqueMenu);
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name == "Battle") return;
        ObserverSelectionUi();
    }

    private void ObserverSelectionUi()
    {
        EventSystem systeme = EventSystem.current;
        if (systeme == null) return;
        GameObject courant = systeme.currentSelectedGameObject;
        if (courant == derniereSelection) return;

        derniereSelection = courant;
        if (ignorerProchaineSelection)
        {
            ignorerProchaineSelection = false;
            return;
        }

        if (courant != null)
            JouerLocal(TypeSonMenu.Curseur);
    }

    public static void JouerSon(TypeSonMenu type)
    {
        if (instance != null)
        {
            instance.JouerLocal(type);
            return;
        }

        BattleAudio audioCombat = FindAnyObjectByType<BattleAudio>();
        if (audioCombat != null)
            audioCombat.JouerSonMenu(type);
    }

    public void JouerLocal(TypeSonMenu type)
    {
        if (banque == null || sourceUi == null) return;
        AudioClip clip = LireClipMenu(banque, type);
        if (clip != null)
            sourceUi.PlayOneShot(clip, banque.volumeMenus);
    }

    public static AudioClip LireClipMenu(BanqueAudioCombat source, TypeSonMenu type)
    {
        if (source == null) return null;
        return type switch
        {
            TypeSonMenu.Curseur => source.uiCurseur,
            TypeSonMenu.Valider => source.uiValider,
            TypeSonMenu.Retour => source.uiRetour,
            TypeSonMenu.Pause => source.uiPause,
            TypeSonMenu.ChangementPage => source.uiChangementPage,
            TypeSonMenu.Transition => source.uiTransition,
            _ => null
        };
    }
}
