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
    Transition,
    ChangerCostume,
    ConfirmerSelection
}

// Gère la musique continue des menus et les sons de navigation UI.
[DisallowMultipleComponent]
public sealed class MenuAudio : MonoBehaviour
{
    private const double DelaiNomPersonnageDsp = 0.26;

    private static MenuAudio instance;
    private static int frameCurseurIgnore = -1;

    [SerializeField] private BanqueAudioCombat banque;

    private LecteurMusiqueBoucle lecteurMusique;
    private AudioSource sourceUi;
    private AudioSource sourceNom;
    private GameObject derniereSelection;
    private bool ignorerProchaineSelection = true;
    private bool dansSceneCombat;

    public static MenuAudio Instance => instance;
    public BanqueAudioCombat Banque => banque;
    public static bool CurseurIgnoreCetteFrame => frameCurseurIgnore == Time.frameCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReinitialiserSession()
    {
        instance = null;
        frameCurseurIgnore = -1;
    }

    public static void IgnorerCurseurCetteFrame() => frameCurseurIgnore = Time.frameCount;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            if (instance.banque == null && banque != null)
            {
                instance.banque = banque;
                instance.ActualiserMusiquePourScene(SceneManager.GetActiveScene().name);
            }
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
        sourceNom = gameObject.AddComponent<AudioSource>();
        sourceNom.playOnAwake = false;
        sourceNom.spatialBlend = 0f;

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
        dansSceneCombat = nomScene == ScenesJeu.Battle;
        if (banque == null) return;
        if (dansSceneCombat)
        {
            lecteurMusique.Arreter();
            sourceNom.Stop();
        }
        else
            lecteurMusique.Jouer(banque.musiqueMenu);
    }

    private void Update()
    {
        if (dansSceneCombat) return;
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

        if (courant != null && !CurseurIgnoreCetteFrame)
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

    private void JouerLocal(TypeSonMenu type)
    {
        if (banque == null || sourceUi == null) return;
        AudioClip clip = LireClipMenu(banque, type);
        if (clip != null)
            sourceUi.PlayOneShot(clip, banque.volumeMenus);
    }

    public void ConfirmerPersonnage()
    {
        JouerLocal(TypeSonMenu.ConfirmerSelection);
        if (banque == null || banque.mitsurugi == null) return;

        sourceNom.Stop();
        sourceNom.clip = banque.mitsurugi;
        sourceNom.volume = banque.volumeAnnonceur;
        // Le nom entre après la première attaque du son de confirmation.
        sourceNom.PlayScheduled(AudioSettings.dspTime + DelaiNomPersonnageDsp);
    }

    public void AttenuerMusique(float facteur) => lecteurMusique.DefinirAttenuation(facteur);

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
            TypeSonMenu.ChangerCostume => source.uiChangerCostume,
            TypeSonMenu.ConfirmerSelection => source.uiConfirmerSelection,
            _ => null
        };
    }
}
