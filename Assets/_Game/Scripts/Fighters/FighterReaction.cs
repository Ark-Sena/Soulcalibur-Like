using System;
using UnityEngine;

public class FighterReaction : MonoBehaviour
{
    [Header("Horizontal : réactions provisoires (secondes)")]
    [SerializeField, Min(0f)] private float hitstunHorizontal = 18f / 60f;
    [SerializeField, Min(0f)] private float blockstunHorizontal = 9f / 60f;

    [Header("Vertical : réactions provisoires (secondes)")]
    [SerializeField, Min(0f)] private float hitstunVertical = 24f / 60f;
    [SerializeField, Min(0f)] private float blockstunVertical = 10f / 60f;

    [Header("Kick : réactions provisoires (secondes)")]
    [SerializeField, Min(0f)] private float hitstunKick = 15f / 60f;
    [SerializeField, Min(0f)] private float blockstunKick = 8f / 60f;

    private float finHitstun;
    private float finBlockstun;

    public bool HitstunActif => isActiveAndEnabled && Time.time < finHitstun;
    public bool BlockstunActif => isActiveAndEnabled && Time.time < finBlockstun;
    public bool PeutAgir => !HitstunActif && !BlockstunActif;
    public bool PeutGarder => !HitstunActif;
    public event Action CoupRecu;

    private void OnEnable() => Reinitialiser();
    private void OnDisable() => Reinitialiser();

    public void RecevoirCoup(CombatAction action)
    {
        finBlockstun = 0f;
        finHitstun = Mathf.Max(finHitstun, Time.time + DureeHitstun(action));
        // Même avec une durée nulle, un coup reçu interrompt l'attaque.
        CoupRecu?.Invoke();
    }

    public void BloquerCoup(CombatAction action)
    {
        // Chaque impact ouvre un délai ; aucune jauge ne s'accumule.
        finBlockstun = Mathf.Max(finBlockstun, Time.time + DureeBlockstun(action));
    }

    public void Reinitialiser()
    {
        finHitstun = 0f;
        finBlockstun = 0f;
    }

    private float DureeHitstun(CombatAction action)
    {
        switch (action)
        {
            case CombatAction.Horizontal: return Mathf.Max(0f, hitstunHorizontal);
            case CombatAction.Vertical: return Mathf.Max(0f, hitstunVertical);
            case CombatAction.Kick: return Mathf.Max(0f, hitstunKick);
            default: return 0f;
        }
    }

    private float DureeBlockstun(CombatAction action)
    {
        switch (action)
        {
            case CombatAction.Horizontal: return Mathf.Max(0f, blockstunHorizontal);
            case CombatAction.Vertical: return Mathf.Max(0f, blockstunVertical);
            case CombatAction.Kick: return Mathf.Max(0f, blockstunKick);
            default: return 0f;
        }
    }
}
