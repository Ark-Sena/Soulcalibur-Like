using System;
using UnityEngine;

public class FighterReaction : MonoBehaviour
{
    private float finHitstun;
    private float finBlockstun;

    public bool HitstunActif => isActiveAndEnabled && Time.time < finHitstun;
    public bool BlockstunActif => isActiveAndEnabled && Time.time < finBlockstun;
    public bool PeutAgir => !HitstunActif && !BlockstunActif;
    public bool PeutGarder => !HitstunActif;
    // La présentation observe l'impact ; elle ne décide ni des dégâts ni de la durée d'immobilisation.
    public uint NumeroImpact { get; private set; }
    public CombatAction ActionImpact { get; private set; }
    public AttackHeight HauteurImpact { get; private set; }
    public bool AccroupiALImpact { get; private set; }
    public event Action CoupRecu;

    private void OnEnable() => Reinitialiser();
    private void OnDisable() => Reinitialiser();

    public void RecevoirCoup(CombatAction action, AttackHeight hauteur, bool accroupi, float duree)
    {
        finBlockstun = 0f;
        finHitstun = Mathf.Max(finHitstun, Time.time + Mathf.Max(0f, duree));
        EnregistrerImpact(action, hauteur, accroupi);
        // Même avec une durée nulle, un coup reçu interrompt l'attaque.
        CoupRecu?.Invoke();
    }

    public void BloquerCoup(CombatAction action, AttackHeight hauteur, bool accroupi, float duree)
    {
        // Chaque impact ouvre un délai ; aucune jauge ne s'accumule.
        finBlockstun = Mathf.Max(finBlockstun, Time.time + Mathf.Max(0f, duree));
        EnregistrerImpact(action, hauteur, accroupi);
    }

    private void EnregistrerImpact(CombatAction action, AttackHeight hauteur, bool accroupi)
    {
        ActionImpact = action;
        HauteurImpact = hauteur;
        AccroupiALImpact = accroupi;
        NumeroImpact++;
    }

    public void Reinitialiser()
    {
        finHitstun = 0f;
        finBlockstun = 0f;
    }
}
