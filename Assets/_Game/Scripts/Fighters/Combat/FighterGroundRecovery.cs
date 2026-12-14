using System;
using UnityEngine;

public enum PostureAuSol { Dos, Ventre }

// Le moteur déplace la capsule. L'Animator joue le geste correspondant sur le modèle.
[DisallowMultipleComponent]
[RequireComponent(typeof(FighterCombat), typeof(FighterMovement), typeof(FighterRingOut))]
public sealed class FighterGroundRecovery : MonoBehaviour
{
    private enum Geste { Attente, Releve, Avant, Arriere, Droite, Gauche, Attaque, Ukemi }

    [Serializable]
    public class Trajet
    {
        public AnimationClip clip = null;
        public AnimationCurve lateral = new();
        public AnimationCurve avance = new();

        public Vector3 Position(int tick) => new Vector3(lateral.Evaluate(tick), 0f, avance.Evaluate(tick));
    }

    [Serializable]
    private class Mouvements
    {
        public Trajet releve = new();
        public Trajet avant = new();
        public Trajet arriere = new();
        public Trajet droite = new();
        public Trajet gauche = new();
        public Trajet attaque = new();

        public Trajet Pour(Geste geste) => geste switch
        {
            Geste.Avant => avant,
            Geste.Arriere => arriere,
            Geste.Droite => droite,
            Geste.Gauche => gauche,
            Geste.Attaque => attaque,
            _ => releve
        };
    }

    [Tooltip("Trajets cumulés de la capsule en mètres, en ticks de 20 ms.")]
    [SerializeField] private Mouvements surLeDos, surLeVentre;
    [Tooltip("Ticks à 50 Hz pendant lesquels une attaque peut être préparée avant la fin d’un ukemi.")]
    [SerializeField, Min(0)] private int anticipationAttaqueUkemi = 8;
    private FighterInput commandes;
    private FighterCombat combat;
    private FighterMovement mouvement;
    private FighterMotor moteur;
    private FighterHealth sante;
    private FighterRingOut sortie;
    private PostureAuSol posture;
    private Geste geste;
    private Geste commandeBreve;
    private Trajet trajet;
    private CombatAction? boutonAttaque;
    private Quaternion axeTrajet, orientationInitiale, orientationFinale;
    private double debut;
    private int duree;
    private int repriseUkemi;
    private int etatUkemi;

    private const int DureeChuteTicks = 9;
    private const int NombreGestesParPosture = 7;

    public bool Actif { get; private set; }
    public bool EnUkemi => Actif && Ukemi;
    // Le calque Sol contient sept gestes par posture, puis les ukemis de chaque type de chute.
    public int EtatAnimator
    {
        get
        {
            if (!Actif) return 0;
            return Ukemi ? etatUkemi : 1 + (int)posture * NombreGestesParPosture + (int)geste;
        }
    }
    private bool Ukemi => geste == Geste.Ukemi;
    public bool BloqueCommandes => Actif && (!Ukemi || Tick < repriseUkemi);
    private int Tick => Mathf.RoundToInt((float)((Time.fixedTimeAsDouble - debut) / Time.fixedDeltaTime));
    private bool Lateral => geste == Geste.Droite || geste == Geste.Gauche;
    public bool Couche => Actif && !Ukemi && (geste == Geste.Attente || Lateral || Tick < DureeChuteTicks);
    private bool PeutSeRelever => isActiveAndEnabled && sante != null && sante.EstVivant &&
        sortie != null && !sortie.EstSortiDuRing && combat != null && combat.isActiveAndEnabled;

    private void Awake()
    {
        commandes = GetComponent<FighterInput>();
        combat = GetComponent<FighterCombat>();
        mouvement = GetComponent<FighterMovement>();
        moteur = GetComponent<FighterMotor>();
        sante = GetComponent<FighterHealth>();
        sortie = GetComponent<FighterRingOut>();
    }

    private void OnEnable() => sortie.SortieDuRing += Reinitialiser;

    private void OnDisable()
    {
        sortie.SortieDuRing -= Reinitialiser;
        Reinitialiser();
    }

    public void Tomber(PostureAuSol position)
    {
        if (!PeutSeRelever) return;
        Reinitialiser();
        Actif = true;
        posture = position;
        debut = Time.fixedTimeAsDouble;
        LireCommande();
    }

    public DirectionUkemi ChoisirDirectionUkemi(Vector2 direction)
    {
        if (direction.y != 0f)
            return mouvement.EstVersArriere(direction.y) ? DirectionUkemi.Droite : DirectionUkemi.Gauche;
        return direction.x == 0f || mouvement.EstVersArriere(direction.x) ? DirectionUkemi.Arriere : DirectionUkemi.Avant;
    }

    public bool CommencerUkemi(FighterUkemiProfile profil, DirectionUkemi sens)
    {
        if (!PeutSeRelever) return false;
        Reinitialiser();
        Actif = true;
        geste = Geste.Ukemi;
        etatUkemi = profil.EtatAnimator(sens);
        var recuperation = profil.Pour(sens);
        moteur.ArreterRecul();
        repriseUkemi = recuperation.reprise;
        CommencerTrajet(recuperation);
        return true;
    }

    public bool TraiterAttaque(CombatAction bouton, CombatAction coupDebout)
    {
        if (!Actif) return false;
        if (!BloqueCommandes)
        {
            Reinitialiser();
            return false;
        }
        if (!commandes.Guard && !boutonAttaque.HasValue)
        {
            if (geste == Geste.Attente) boutonAttaque = bouton;
            else if (Ukemi && Tick >= repriseUkemi - anticipationAttaqueUkemi) boutonAttaque = coupDebout;
        }
        return true;
    }

    // Un appui entre deux ticks reste disponible si le combattant pouvait déjà se relever.
    public void MemoriserEntree(bool garde, Vector2 direction)
    {
        if (!Actif || geste != Geste.Attente || commandeBreve == Geste.Releve) return;
        if (garde) commandeBreve = Geste.Releve;
        else if (direction.y != 0f) commandeBreve = mouvement.EstVersArriere(direction.y) ? Geste.Droite : Geste.Gauche;
        else if (direction.x != 0f) commandeBreve = mouvement.EstVersArriere(direction.x) ? Geste.Arriere : Geste.Avant;
    }

    private void LireCommande()
    {
        // En Practice, le mannequin immobile commence son relevé deux ticks après la libération.
        bool releveAutomatique = commandes.Mannequin && GameModeSelection.ModeChoisi == GameMode.Training && Tick >= 2;
        MemoriserEntree(commandes.Guard || releveAutomatique, commandes.Deplacement);
        geste = boutonAttaque.HasValue && commandeBreve != Geste.Releve ? Geste.Attaque : commandeBreve;
        if (geste == Geste.Attente) return;
        commandeBreve = Geste.Attente;

        CommencerTrajet((posture == PostureAuSol.Dos ? surLeDos : surLeVentre).Pour(geste));
    }

    private void CommencerTrajet(Trajet mouvementChoisi)
    {
        debut = Time.fixedTimeAsDouble;
        trajet = mouvementChoisi;
        duree = trajet.clip != null ? Mathf.Max(1, Mathf.RoundToInt(trajet.clip.length / Time.fixedDeltaTime)) : 1;
        Vector3 versAdversaire = combat != null && combat.Adversaire != null
            ? Vector3.ProjectOnPlane(combat.Adversaire.transform.position - transform.position, Vector3.up)
            : Vector3.zero;
        axeTrajet = versAdversaire.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(versAdversaire) : transform.rotation;
        orientationInitiale = transform.rotation;
        orientationFinale = Lateral ? axeTrajet * Quaternion.Euler(0f, 180f, 0f) : axeTrajet;
    }

    private void FixedUpdate()
    {
        if (!Actif) return;
        if (geste == Geste.Attente)
        {
            LireCommande();
            return;
        }

        int tick = Tick;
        if (tick <= 0) return;
        if (moteur != null)
            moteur.Deplacer(axeTrajet * (trajet.Position(tick) - trajet.Position(tick - 1)));
        int dureeRotation = Mathf.Max(1, Mathf.Min(DureeChuteTicks, duree));
        transform.rotation = Quaternion.Slerp(orientationInitiale, orientationFinale, (float)tick / dureeRotation);
        bool reprendLaMain = Ukemi && tick >= repriseUkemi &&
            (boutonAttaque.HasValue || (commandes != null && (commandes.Guard || commandes.Deplacement != Vector2.zero)));
        if (tick < duree && !reprendLaMain) return;
        if (Lateral)
        {
            geste = Geste.Attente;
            boutonAttaque = null;
            return;
        }

        CombatAction? attaque = Ukemi ? boutonAttaque : null;
        if (geste == Geste.Attaque) attaque = CoupDuSol(boutonAttaque.Value);
        Reinitialiser();
        if (attaque.HasValue)
        {
            if (moteur != null && combat != null && combat.Adversaire != null)
                moteur.OrienterVers(combat.Adversaire.transform.position);
            combat?.Attaquer(attaque.Value);
        }
    }

    private CombatAction CoupDuSol(CombatAction bouton)
    {
        bool dos = posture == PostureAuSol.Dos;
        if (bouton == CombatAction.Horizontal) return dos ? CombatAction.HorizontaleDuDos : CombatAction.HorizontaleDuVentre;
        if (bouton == CombatAction.Vertical) return dos ? CombatAction.VerticaleDuDos : CombatAction.VerticaleDuVentre;
        return dos ? CombatAction.PiedDuDos : CombatAction.PiedDuVentre;
    }

    public void Reinitialiser()
    {
        Actif = false;
        boutonAttaque = null;
        commandeBreve = Geste.Attente;
        geste = Geste.Attente;
    }
}
