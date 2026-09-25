using System;
using System.Collections;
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
    private string messageRound = "";

    public float TempsRestant => tempsRestant;
    public int NumeroRound => numeroRound;
    public int VictoiresBleues => victoiresBleues;
    public int VictoiresRouges => victoiresRouges;
    public bool CombatActif => combatActif;
    public string MessageRound => messageRound;
    public event Action EtatModifie;

    [Header("Rounds")]
    [SerializeField, Min(1f)] private float dureeRound = 60f;
    [SerializeField, Min(0f)] private float pauseDebut = 1f;
    [SerializeField, Min(0f)] private float pauseFin = 2f;

    private Vector3 positionBleue;
    private Vector3 positionRouge;
    private Quaternion rotationBleue;
    private Quaternion rotationRouge;
    private Behaviour[] commandes;
    private bool[] commandesInitiales;

    private IEnumerator Start()
    {
        if (combattantBleu == null || combattantRouge == null)
        {
            Debug.LogError("BattleManager : renseigner les deux combattants.", this);
            yield break;
        }

        positionBleue = combattantBleu.transform.position;
        positionRouge = combattantRouge.transform.position;
        rotationBleue = combattantBleu.transform.rotation;
        rotationRouge = combattantRouge.transform.rotation;
        commandes = new Behaviour[]
        {
            combattantBleu.GetComponent<FighterInput>(),
            combattantBleu.GetComponent<FighterMovement>(),
            combattantBleu.GetComponent<FighterCombat>(),
            combattantRouge.GetComponent<FighterInput>(),
            combattantRouge.GetComponent<FighterMovement>(),
            combattantRouge.GetComponent<FighterCombat>()
        };
        commandesInitiales = new bool[commandes.Length];
        for (int i = 0; i < commandes.Length; i++)
            commandesInitiales[i] = commandes[i] != null && commandes[i].enabled;

        numeroRound = 1;
        victoiresBleues = 0;
        victoiresRouges = 0;

        if (GameModeSelection.ModeChoisi == GameMode.Training)
        {
            ReinitialiserRound();
            messageRound = "ENTRAÎNEMENT";
            combatActif = true;
            ActiverCommandes(true);
            EtatModifie?.Invoke();
            // Pas de décompte, de résultat ni de round suivant en Training.
            yield break;
        }

        while (true)
        {
            ActiverCommandes(false);
            ReinitialiserRound();
            messageRound = "ROUND " + numeroRound;
            EtatModifie?.Invoke();
            yield return new WaitForSeconds(pauseDebut);

            messageRound = "";
            combatActif = true;
            ActiverCommandes(true);
            EtatModifie?.Invoke();

            // Attend un KO ou la fin du temps. Le manager est seul à décrémenter le timer.
            while (combattantBleu.PointsVie > 0 && combattantRouge.PointsVie > 0 && tempsRestant > 0f)
            {
                yield return null;
                tempsRestant = Mathf.Max(0f, tempsRestant - Time.deltaTime);
                EtatModifie?.Invoke();
            }

            ActiverCommandes(false);
            combatActif = false;
            AttribuerVictoire();
            EtatModifie?.Invoke();
            yield return new WaitForSeconds(pauseFin);

            if (victoiresBleues >= 2 || victoiresRouges >= 2)
            {
                messageRound = victoiresBleues >= 2 ? "BLEU GAGNE" : "ROUGE GAGNE";
                EtatModifie?.Invoke();
                yield break;
            }

            numeroRound++;
        }
    }

    private void ReinitialiserRound()
    {
        combattantBleu.RestaurerVie();
        combattantRouge.RestaurerVie();
        combattantBleu.transform.SetPositionAndRotation(positionBleue, rotationBleue);
        combattantRouge.transform.SetPositionAndRotation(positionRouge, rotationRouge);
        tempsRestant = dureeRound;
        combatActif = false;
    }

    private void AttribuerVictoire()
    {
        if (combattantBleu.PointsVie > combattantRouge.PointsVie)
        {
            victoiresBleues++;
            messageRound = "POINT BLEU";
        }
        else if (combattantRouge.PointsVie > combattantBleu.PointsVie)
        {
            victoiresRouges++;
            messageRound = "POINT ROUGE";
        }
        else
        {
            messageRound = "ÉGALITÉ";
        }
    }

    private void ActiverCommandes(bool actives)
    {
        for (int i = 0; i < commandes.Length; i++)
            if (commandes[i] != null)
                commandes[i].enabled = actives && commandesInitiales[i];
    }
}

