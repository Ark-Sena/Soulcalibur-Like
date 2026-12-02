using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterHealth combattantBleu;
    [SerializeField] private FighterHealth combattantRouge;
    private float tempsRestant = 60f;
    private int numeroRound = 1;
    private int victoiresBleues;
    private int victoiresRouges;
    private bool combatActif;
    private string annonceRound;

    public float TempsRestant => tempsRestant;
    public int SecondesRestantes => Mathf.CeilToInt(tempsRestant);
    public int NumeroRound => numeroRound;
    public int VictoiresBleues => victoiresBleues;
    public int VictoiresRouges => victoiresRouges;
    public bool CombatActif => combatActif;
    public string MessageRound => annonceRound ?? $"ROUND {numeroRound}";
    public event Action EtatModifie;

    [Header("Rounds")]
    [SerializeField, Min(1f)] private float dureeRound = 60f;
    [SerializeField, Min(0f)] private float pauseDebut = 1f;
    [SerializeField, Min(0f)] private float pauseFin = 2f;

    [Header("Sorties d'arène")]
    [SerializeField, Min(0.1f)] private float profondeurChute = 3f;

    private Vector3 positionBleue;
    private Vector3 positionRouge;
    private Quaternion rotationBleue;
    private Quaternion rotationRouge;
    private List<Behaviour> commandesActivesAuDepart;
    private FighterRingOut sortieBleue;
    private FighterRingOut sortieRouge;
    private Arena arene;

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
        sortieBleue = combattantBleu.GetComponent<FighterRingOut>();
        sortieRouge = combattantRouge.GetComponent<FighterRingOut>();
        commandesActivesAuDepart = new List<Behaviour>
        {
            combattantBleu.GetComponent<FighterInput>(),
            combattantBleu.GetComponent<FighterMovement>(),
            combattantBleu.GetComponent<FighterCombat>(),
            combattantRouge.GetComponent<FighterInput>(),
            combattantRouge.GetComponent<FighterMovement>(),
            combattantRouge.GetComponent<FighterCombat>()
        };
        commandesActivesAuDepart.RemoveAll(commande => commande == null || !commande.enabled);

        numeroRound = 1;
        victoiresBleues = 0;
        victoiresRouges = 0;

        if (GameModeSelection.ModeChoisi == GameMode.Training)
            StartCoroutine(JouerTraining());
        else
            StartCoroutine(JouerVersus());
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
            while (combattantBleu.EstVivant && !RingOutSurvenu()) yield return null;
            ActiverCommandes(false);
            combatActif = false;
            annonceRound = RingOutSurvenu() ? "RING OUT" : "K.-O.";
            EtatModifie?.Invoke();
            yield return new WaitForSeconds(pauseFin);
        }
    }

    private IEnumerator JouerVersus()
    {
        while (true)
        {
            ActiverCommandes(false);
            ReinitialiserRound();
            annonceRound = null;
            EtatModifie?.Invoke();
            yield return new WaitForSeconds(pauseDebut);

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
                annonceRound = victoiresBleues >= 2 ? "BLEU GAGNE" : "ROUGE GAGNE";
                EtatModifie?.Invoke();
                yield break;
            }

            numeroRound++;
        }
    }

    private void Update()
    {
        if (!combatActif || Time.timeScale == 0f) return;
        bool chuteBleue = EstEnChute(combattantBleu, positionBleue.y);
        bool chuteRouge = EstEnChute(combattantRouge, positionRouge.y);
        if (chuteBleue) sortieBleue?.SignalerChute();
        if (chuteRouge) sortieRouge?.SignalerChute();
    }

    private bool EstEnChute(FighterHealth combattant, float hauteurDepart)
    {
        CharacterController forme = combattant.GetComponent<CharacterController>();
        Vector3 pointDeTest = forme != null ? forme.bounds.center : combattant.transform.position;
        return (arene != null && arene.DetecterChute(pointDeTest)) ||
            combattant.transform.position.y < hauteurDepart - profondeurChute;
    }

    private void ReinitialiserRound()
    {
        sortieBleue?.Reinitialiser();
        sortieRouge?.Reinitialiser();
        combattantBleu.RestaurerVie();
        combattantRouge.RestaurerVie();
        ReplacerCombattant(combattantBleu, positionBleue, rotationBleue);
        ReplacerCombattant(combattantRouge, positionRouge, rotationRouge);
        Camera.main?.GetComponent<BattleCamera>()?.ReinitialiserCadrage();
        tempsRestant = dureeRound;
        combatActif = false;
    }

    private static void ReplacerCombattant(FighterHealth combattant, Vector3 position, Quaternion rotation)
    {
        FighterMotor moteur = combattant.GetComponent<FighterMotor>();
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
            annonceRound = RingOutSurvenu() ? "RING OUT : POINT BLEU" : "POINT BLEU";
        }
        else if (victoireRouge)
        {
            victoiresRouges++;
            annonceRound = RingOutSurvenu() ? "RING OUT : POINT ROUGE" : "POINT ROUGE";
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
            if (commande != null)
                commande.enabled = actives;
    }
}

