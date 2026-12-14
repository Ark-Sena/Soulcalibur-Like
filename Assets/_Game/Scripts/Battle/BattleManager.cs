using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterHealth combattantBleu;
    [SerializeField] private FighterHealth combattantRouge;
    [SerializeField] private FighterAI intelligenceRouge;

    private static string NomRouge => GameModeSelection.ContreIA ? "CPU" : "JOUEUR 2";

    [Header("Rounds")]
    [SerializeField, Min(1f)] private float dureeRound = 60f;
    [SerializeField, Min(0f)] private float pauseDebut = 1f;
    [Tooltip("Attente maximale de la voix avant Fight en Versus, en secondes.")]
    [SerializeField, Min(0f)] private float attenteAnnonceMax = 2.54f;
    [SerializeField, Min(0f)] private float pauseFin = 2f;

    [Header("Sorties d'arène")]
    [SerializeField, Min(0.1f)] private float profondeurChute = 3f;

    private float tempsRestant = 60f;
    private int numeroRound = 1;
    private int victoiresBleues;
    private int victoiresRouges;
    private bool combatActif;
    private string annonceRound;

    private Vector3 positionBleue;
    private Vector3 positionRouge;
    private Quaternion rotationBleue;
    private Quaternion rotationRouge;
    private CharacterController controleurBleu;
    private CharacterController controleurRouge;
    private FighterMotor moteurBleu;
    private FighterMotor moteurRouge;
    private FighterRingOut sortieBleue;
    private FighterRingOut sortieRouge;
    private List<Behaviour> commandesActivesAuDepart;
    private Arena arene;

    public int SecondesRestantes => Mathf.CeilToInt(tempsRestant);
    public int NumeroRound => numeroRound;
    public int VictoiresBleues => victoiresBleues;
    public int VictoiresRouges => victoiresRouges;
    public bool CombatActif => combatActif;
    public bool MatchTermine { get; private set; }
    public string MessageRound => annonceRound ?? $"ROUND {numeroRound}";
    public event Action EtatModifie;

    private void Start()
    {
        if (combattantBleu == null || combattantRouge == null)
        {
            Debug.LogError("BattleManager : renseigner les deux combattants.", this);
            return;
        }

        BattleArenaLoader chargeurArene = GetComponent<BattleArenaLoader>();
        if (chargeurArene != null)
            arene = chargeurArene.ChargerArene(combattantBleu.transform, combattantRouge.transform);

        positionBleue = combattantBleu.transform.position;
        positionRouge = combattantRouge.transform.position;
        rotationBleue = combattantBleu.transform.rotation;
        rotationRouge = combattantRouge.transform.rotation;

        controleurBleu = combattantBleu.GetComponent<CharacterController>();
        controleurRouge = combattantRouge.GetComponent<CharacterController>();
        moteurBleu = combattantBleu.GetComponent<FighterMotor>();
        moteurRouge = combattantRouge.GetComponent<FighterMotor>();
        sortieBleue = combattantBleu.GetComponent<FighterRingOut>();
        sortieRouge = combattantRouge.GetComponent<FighterRingOut>();

        commandesActivesAuDepart = new List<Behaviour>(8);
        AjouterCommandesCombattant(combattantBleu);
        AjouterCommandesCombattant(combattantRouge);

        numeroRound = 1;
        victoiresBleues = 0;
        victoiresRouges = 0;

        if (GameModeSelection.ModeChoisi == GameMode.Training)
            StartCoroutine(JouerTraining());
        else
            StartCoroutine(JouerVersus());
    }

    private void AjouterCommandesCombattant(FighterHealth combattant)
    {
        AjouterSiActif(combattant.GetComponent<FighterInput>());
        AjouterSiActif(combattant.GetComponent<FighterMovement>());
        AjouterSiActif(combattant.GetComponent<FighterCombat>());
        AjouterSiActif(combattant.GetComponent<FighterProjection>());
    }

    private void AjouterSiActif(Behaviour commande)
    {
        if (commande != null && commande.enabled)
            commandesActivesAuDepart.Add(commande);
    }

    private IEnumerator JouerTraining()
    {
        while (true)
        {
            ReinitialiserRound();
            annonceRound = "ENTRAÎNEMENT";
            combatActif = true;
            ActiverCommandes(true);
            EtatModifie?.Invoke();

            // Le mannequin rouge régénère ses PV sur place. Le K.-O. du joueur relance la séance.
            while (combattantBleu.EstVivant && !RingOutSurvenu())
                yield return null;

            ActiverCommandes(false);
            combatActif = false;
            annonceRound = RingOutSurvenu() ? "RING OUT" : "K.-O.";
            EtatModifie?.Invoke();
            yield return new WaitForSeconds(pauseFin);
        }
    }

    private IEnumerator JouerVersus()
    {
        BattleAudio audioCombat = GetComponent<BattleAudio>();
        while (true)
        {
            ActiverCommandes(false);
            ReinitialiserRound();
            annonceRound = null;
            EtatModifie?.Invoke();
            // BattleAudio vient de programmer le numéro de manche et la réplique éventuelle.
            float annonce = audioCombat != null ? audioCombat.TempsAnnonceRestant : 0f;
            yield return new WaitForSeconds(Mathf.Max(pauseDebut, Mathf.Min(annonce, attenteAnnonceMax)));

            combatActif = true;
            ActiverCommandes(true);
            EtatModifie?.Invoke();

            // Attend un KO, un ring out ou la fin du temps. Le manager possède le résultat du round.
            while (combattantBleu.PointsVie > 0 && combattantRouge.PointsVie > 0 &&
                !RingOutSurvenu() && tempsRestant > 0f)
            {
                yield return null;
                int secondesAvant = SecondesRestantes;
                tempsRestant = Mathf.Max(0f, tempsRestant - Time.deltaTime);
                if (SecondesRestantes != secondesAvant)
                    EtatModifie?.Invoke();
            }

            ActiverCommandes(false);
            combatActif = false;
            AttribuerVictoire();
            EtatModifie?.Invoke();
            yield return new WaitForSeconds(pauseFin);

            if (victoiresBleues >= 2 || victoiresRouges >= 2)
            {
                MatchTermine = true;
                annonceRound = victoiresBleues >= 2 ? "JOUEUR 1 GAGNE" : $"{NomRouge} GAGNE";
                EtatModifie?.Invoke();
                yield break;
            }

            numeroRound++;
        }
    }

    private void Update()
    {
        if (!combatActif || Time.timeScale == 0f) return;

        if (EstEnChute(combattantBleu, controleurBleu, positionBleue.y))
            sortieBleue?.SignalerChute();

        if (EstEnChute(combattantRouge, controleurRouge, positionRouge.y))
            sortieRouge?.SignalerChute();
    }

    private bool EstEnChute(FighterHealth combattant, CharacterController forme, float hauteurDepart)
    {
        Vector3 pointDeTest = forme != null ? forme.bounds.center : combattant.transform.position;
        bool sousLimiteSecours = combattant.transform.position.y < hauteurDepart - profondeurChute;
        return arene != null ? arene.DetecterChute(pointDeTest, sousLimiteSecours) : sousLimiteSecours;
    }

    private void ReinitialiserRound()
    {
        sortieBleue?.Reinitialiser();
        sortieRouge?.Reinitialiser();
        combattantBleu.RestaurerVie();
        combattantRouge.RestaurerVie();
        ReplacerCombattant(combattantBleu, moteurBleu, positionBleue, rotationBleue);
        ReplacerCombattant(combattantRouge, moteurRouge, positionRouge, rotationRouge);
        Camera.main?.GetComponent<BattleCamera>()?.ReinitialiserCadrage();
        tempsRestant = dureeRound;
        combatActif = false;
    }

    private static void ReplacerCombattant(FighterHealth combattant, FighterMotor moteur, Vector3 position, Quaternion rotation)
    {
        if (moteur != null) moteur.Replacer(position, rotation);
        else combattant.transform.SetPositionAndRotation(position, rotation);
    }

    private void AttribuerVictoire()
    {
        bool bleuElimine = !combattantBleu.EstVivant || (sortieBleue != null && sortieBleue.EstSortiDuRing);
        bool rougeElimine = !combattantRouge.EstVivant || (sortieRouge != null && sortieRouge.EstSortiDuRing);
        bool victoireBleue = !bleuElimine && (rougeElimine || combattantBleu.PointsVie > combattantRouge.PointsVie);
        bool victoireRouge = !rougeElimine && (bleuElimine || combattantRouge.PointsVie > combattantBleu.PointsVie);

        if (victoireBleue)
        {
            victoiresBleues++;
            annonceRound = RingOutSurvenu() ? "RING OUT : POINT JOUEUR 1" : "POINT JOUEUR 1";
        }
        else if (victoireRouge)
        {
            victoiresRouges++;
            annonceRound = RingOutSurvenu() ? $"RING OUT : POINT {NomRouge}" : $"POINT {NomRouge}";
        }
        else
        {
            // Conserve l'égalité du prototype ; points simultanés / sudden death SCII restent à traiter.
            annonceRound = "ÉGALITÉ";
        }
    }

    private bool RingOutSurvenu()
    {
        return (sortieBleue != null && sortieBleue.EstSortiDuRing) ||
            (sortieRouge != null && sortieRouge.EstSortiDuRing);
    }

    private void ActiverCommandes(bool actives)
    {
        foreach (Behaviour commande in commandesActivesAuDepart)
        {
            if (commande != null)
                commande.enabled = actives;
        }
        if (intelligenceRouge != null)
            intelligenceRouge.enabled = actives && GameModeSelection.ContreIA;
    }
}
