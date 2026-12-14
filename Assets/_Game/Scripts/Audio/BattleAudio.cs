using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Observe BattleManager pour rythmer la musique de l'arène, l'annonceur et les sons de pause.
[DisallowMultipleComponent]
public sealed class BattleAudio : MonoBehaviour
{
    private const double DelaiPlanification = 0.03;

    private sealed class PisteAnnonce
    {
        public AudioSource Source;
        public double DebutDsp;
        public double FinDsp;
    }

    [SerializeField] private BanqueAudioCombat banque;
    [SerializeField] private BattleManager gestionnaire;
    [SerializeField] private FighterHealth combattantBleu;
    [SerializeField] private FighterHealth combattantRouge;
    [SerializeField, Range(0f, 1f)] private float facteurVolumePause = 0.35f;

    private LecteurMusiqueBoucle lecteurMusique;
    private readonly List<PisteAnnonce> pistesAnnonceur = new();
    private AudioSource sourceUi;
    private double finDerniereAnnonce;
    private double? debutPauseDsp;
    private bool combatActifPrecedent;
    private int roundAnnonce;
    private bool matchTermineAnnonce;
    private bool initialise;
    private int dernierIndexIntro = -1;
    private int dernierIndexVictoire = -1;
    private GameObject derniereSelectionUi;
    private bool etaitEnMenuUi;

    private double HeureAnnonce => debutPauseDsp ?? AudioSettings.dspTime;
    public float TempsAnnonceRestant => Mathf.Max(0f, (float)(finDerniereAnnonce - HeureAnnonce));

    private void Awake()
    {
        lecteurMusique = gameObject.AddComponent<LecteurMusiqueBoucle>();

        sourceUi = gameObject.AddComponent<AudioSource>();
        sourceUi.playOnAwake = false;
        sourceUi.spatialBlend = 0f;
        sourceUi.ignoreListenerPause = true;
    }

    private void OnEnable()
    {
        if (gestionnaire != null)
            gestionnaire.EtatModifie += SurEtatCombatModifie;
    }

    private void Start()
    {
        if (banque == null) return;
        Arena arene = TryGetComponent(out BattleArenaLoader chargeur)
            ? chargeur.AreneSelectionnee
            : GameModeSelection.AreneChoisie;
        lecteurMusique.Jouer(arene != null && arene.Musique.clip != null
            ? arene.Musique
            : banque.musiqueKaminoi);
    }

    private void OnDisable()
    {
        if (gestionnaire != null)
            gestionnaire.EtatModifie -= SurEtatCombatModifie;

        foreach (PisteAnnonce piste in pistesAnnonceur)
        {
            piste.Source.Stop();
            piste.FinDsp = 0;
        }
        finDerniereAnnonce = 0;
        debutPauseDsp = null;
    }

    private void Update()
    {
        bool enPause = Time.timeScale == 0f;
        if (enPause && !debutPauseDsp.HasValue)
            SuspendreAnnonces();
        else if (!enPause && debutPauseDsp.HasValue && !TransitionScene.EnCours)
            ReprendreAnnonces(debutPauseDsp.Value);

        if (lecteurMusique != null)
        {
            float volume = enPause ? facteurVolumePause : 1f;
            // Le jingle du prochain duel démarre avant que la scène de victoire soit déchargée.
            if (GameModeSelection.ModeChoisi == GameMode.Arcade && gestionnaire != null &&
                gestionnaire.MatchTermine && TransitionScene.EnCours)
                volume = 0f;
            lecteurMusique.DefinirAttenuation(volume);
        }

        bool menuActif = enPause || (gestionnaire != null && gestionnaire.MatchTermine);
        if (!menuActif)
        {
            etaitEnMenuUi = false;
            derniereSelectionUi = null;
            return;
        }

        EventSystem systeme = EventSystem.current;
        if (systeme == null) return;
        GameObject selection = systeme.currentSelectedGameObject;
        if (!etaitEnMenuUi)
        {
            etaitEnMenuUi = true;
            derniereSelectionUi = selection;
            return;
        }

        if (selection != derniereSelectionUi)
        {
            derniereSelectionUi = selection;
            if (selection != null && !MenuAudio.CurseurIgnoreCetteFrame)
                JouerSonMenu(TypeSonMenu.Curseur);
        }
    }

    public void JouerSonMenu(TypeSonMenu type)
    {
        if (banque == null || sourceUi == null) return;
        AudioClip clip = MenuAudio.LireClipMenu(banque, type);
        if (clip != null)
            sourceUi.PlayOneShot(clip, banque.volumeMenus);
    }

    private void SurEtatCombatModifie()
    {
        if (banque == null || gestionnaire == null) return;

        bool training = GameModeSelection.ModeChoisi == GameMode.Training;
        bool actif = gestionnaire.CombatActif;

        if (!initialise)
        {
            initialise = true;
            combatActifPrecedent = actif;
            if (!training && !actif && !gestionnaire.MatchTermine)
                AnnoncerDebutManche(gestionnaire.NumeroRound);
            return;
        }

        if (gestionnaire.MatchTermine && !matchTermineAnnonce)
        {
            matchTermineAnnonce = true;
            AnnoncerVictoireMatch();
            return;
        }

        if (!training && !actif && !combatActifPrecedent && gestionnaire.NumeroRound != roundAnnonce)
        {
            AnnoncerDebutManche(gestionnaire.NumeroRound);
            return;
        }

        if (actif && !combatActifPrecedent)
        {
            combatActifPrecedent = true;
            if (!training)
                JouerSequenceAnnonce(banque.volumeAnnonceur, banque.fight);
            return;
        }

        if (!actif && combatActifPrecedent)
        {
            combatActifPrecedent = false;
            AnnoncerFinManche(training);
        }
    }

    private void AnnoncerDebutManche(int numeroRound)
    {
        roundAnnonce = numeroRound;
        bool mancheFinale = gestionnaire.VictoiresBleues == 1 && gestionnaire.VictoiresRouges == 1;
        if (mancheFinale && banque.finalBattle != null)
        {
            JouerSequenceAnnonce(banque.volumeAnnonceur, banque.finalBattle);
            return;
        }

        AudioClip chiffre = numeroRound switch
        {
            1 => banque.chiffre1,
            2 => banque.chiffre2,
            3 => banque.chiffre3,
            _ => null
        };

        if (numeroRound == 1)
        {
            AudioClip intro = BanqueAudioCombat.ChoisirSansRepetition(banque.voixIntro, ref dernierIndexIntro);
            JouerSequenceAnnonce(banque.volumeAnnonceur, banque.battle, chiffre, intro);
        }
        else
        {
            JouerSequenceAnnonce(banque.volumeAnnonceur, banque.battle, chiffre);
        }
    }

    private void AnnoncerFinManche(bool training)
    {
        var fin = new FinManchePresentation(gestionnaire, combattantBleu, combattantRouge);
        if (training)
        {
            JouerSequenceAnnonce(banque.volumeAnnonceur, fin.SortieDuRing ? banque.ringOut : banque.ko);
            return;
        }

        AudioClip principal;
        if (fin.SortieDuRing) principal = banque.ringOut;
        else if (fin.TempsEcoule) principal = banque.timeOver;
        else if (fin.DoubleKo) principal = banque.doubleKo != null ? banque.doubleKo : banque.ko;
        else principal = banque.ko;

        AudioClip complement = null;
        if (fin.Egalite && !fin.Ko)
            complement = banque.draw;
        else if (fin.VictoireParfaite)
            complement = banque.perfect;

        JouerSequenceAnnonce(banque.volumeAnnonceur, principal, complement);
    }

    private void AnnoncerVictoireMatch()
    {
        if (banque.musiqueVictoire != null)
            lecteurMusique.JouerUneFois(banque.musiqueVictoire, banque.volumeMusiqueVictoire);

        AudioClip replique = BanqueAudioCombat.ChoisirSansRepetition(banque.voixVictoire, ref dernierIndexVictoire);
        JouerSequenceAnnonce(banque.volumeAnnonceur, banque.mitsurugi, banque.wins, replique);
    }

    private void SuspendreAnnonces()
    {
        double maintenant = AudioSettings.dspTime;
        debutPauseDsp = maintenant;
        foreach (PisteAnnonce piste in pistesAnnonceur)
        {
            if (piste.FinDsp <= maintenant) continue;

            // L'horloge audio continue pour le menu. Annuler les départs futurs uniquement.
            if (piste.DebutDsp >= maintenant) piste.Source.Stop();
            else piste.Source.Pause();
        }
    }

    private void ReprendreAnnonces(double debutPause)
    {
        double dureePause = AudioSettings.dspTime - debutPause;
        debutPauseDsp = null;
        if (finDerniereAnnonce <= debutPause) return;

        finDerniereAnnonce += dureePause;
        foreach (PisteAnnonce piste in pistesAnnonceur)
        {
            if (piste.FinDsp <= debutPause) continue;

            bool aProgrammer = piste.DebutDsp >= debutPause;
            piste.DebutDsp += dureePause;
            piste.FinDsp += dureePause;
            if (aProgrammer) piste.Source.PlayScheduled(piste.DebutDsp);
            else piste.Source.UnPause();
        }
    }

    private void JouerSequenceAnnonce(float volume, params AudioClip[] clips)
    {
        double maintenant = HeureAnnonce;
        // Une nouvelle annonce attend la fin de la précédente, même si le combat a déjà repris.
        double instant = Math.Max(maintenant + DelaiPlanification, finDerniereAnnonce);
        foreach (AudioClip clip in clips)
        {
            if (clip == null) continue;

            PisteAnnonce piste = ObtenirPisteLibre(maintenant);
            piste.Source.clip = clip;
            piste.Source.volume = volume;
            piste.DebutDsp = instant;
            if (!debutPauseDsp.HasValue) piste.Source.PlayScheduled(instant);
            instant += (double)clip.samples / clip.frequency;
            piste.FinDsp = instant;
            finDerniereAnnonce = instant;
        }
    }

    private PisteAnnonce ObtenirPisteLibre(double maintenant)
    {
        foreach (PisteAnnonce piste in pistesAnnonceur)
            if (piste.FinDsp <= maintenant)
                return piste;

        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        var nouvellePiste = new PisteAnnonce { Source = source };
        pistesAnnonceur.Add(nouvellePiste);
        return nouvellePiste;
    }
}
