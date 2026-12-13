using System;
using UnityEngine;

public class FighterReaction : MonoBehaviour
{
    private FighterGroundRecovery sol;
    private int tickFinHitstun;
    private int tickFinBlocage;
    private int tickPremierAppuiRiposte;
    private int tickDepartRiposte;
    private int tickDebutChute;
    private int tickReception;
    private bool chute;
    private bool chuteDeLanceur;
    private PostureAuSol? positionChute;
    private FighterUkemiProfile ukemiChute;
    private DirectionUkemi? directionUkemi;

    private static int TickCombat => (int)Math.Round(Time.fixedTimeAsDouble / Time.fixedDeltaTime);
    private int TickChute => TickCombat - tickDebutChute;

    public bool HitstunActif => isActiveAndEnabled && TickCombat < tickFinHitstun;
    public bool BlockstunActif => isActiveAndEnabled && TickCombat < tickFinBlocage;
    public bool PeutMemoriserRiposte => tickDepartRiposte > 0 && PeutGarder &&
        TickCombat >= tickPremierAppuiRiposte && TickCombat < tickDepartRiposte;
    public bool PeutAgir => PeutGarder && !BlockstunActif;
    public bool PeutGarder => !HitstunActif && (sol == null || (!chute && !sol.BloqueCommandes));

    // La présentation observe l'impact ; elle ne décide ni des dégâts ni de la durée d'immobilisation.
    public uint NumeroImpact { get; private set; }
    public CombatAction ActionImpact { get; private set; }
    public AttackHeight HauteurImpact { get; private set; }
    public bool AccroupiALImpact { get; private set; }
    public bool EnChute => isActiveAndEnabled && chute;
    public bool EnChuteALImpact { get; private set; }
    public int TickDuLanceur => EnChute && chuteDeLanceur ? TickChute : -1;
    public int VarianteRebond { get; private set; }

    public event Action CoupRecu;

    private void Awake() => sol = GetComponent<FighterGroundRecovery>();
    private void OnEnable() => Reinitialiser();
    private void OnDisable() => Reinitialiser();

    public void RecevoirCoup(CombatAction action, AttackHeight hauteur, bool accroupi, float duree, bool faitChuter = false,
        PostureAuSol arrivee = PostureAuSol.Dos, FighterUkemiProfile ukemi = null)
    {
        var coup = new FighterAttackProfile.Attaque
        {
            hauteur = hauteur,
            hitstun = duree,
            faitChuter = faitChuter,
            ukemi = ukemi
        };
        RecevoirCoup(action, coup, accroupi, arrivee);
    }

    public void RecevoirCoup(CombatAction action, FighterAttackProfile.Attaque coup, bool accroupi,
        PostureAuSol? arrivee, int varianteRebond = 0)
    {
        int tick = TickCombat;
        EnChuteALImpact = EnChute;
        VarianteRebond = varianteRebond;
        chute = coup.faitChuter || EnChuteALImpact;
        positionChute = arrivee;
        tickDebutChute = tick;
        chuteDeLanceur = !EnChuteALImpact && coup.lanceur;
        ukemiChute = sol != null && !EnChuteALImpact ? coup.ukemi : null;
        tickReception = ukemiChute != null
            ? ukemiChute.DernierAppui + 1
            : Mathf.RoundToInt(coup.hitstun / Time.fixedDeltaTime);
        directionUkemi = null;

        sol?.Reinitialiser();
        tickFinBlocage = 0;
        tickDepartRiposte = 0;

        int fin = tick + EnTicks(coup.hitstun);
        tickFinHitstun = chute ? fin : Mathf.Max(tickFinHitstun, fin);

        EnregistrerImpact(action, coup.hauteur, accroupi);
        // Même avec une durée nulle, un coup reçu interrompt l'attaque.
        CoupRecu?.Invoke();
    }

    public void ContinuerChuteApresCoup()
    {
        // L'impact annule l'ukemi. La pose et l'instant de l'atterrissage restent ceux de la chute.
        ukemiChute = null;
        directionUkemi = null;
        CoupRecu?.Invoke();
    }

    public void DemanderUkemi(Vector2 direction)
    {
        if (chute && sol != null && ukemiChute != null && ukemiChute.Accepte(TickChute))
            directionUkemi = sol.ChoisirDirectionUkemi(direction);
    }

    private void FixedUpdate()
    {
        if (!chute) return;

        int tick = TickChute;
        if (directionUkemi.HasValue && tick >= ukemiChute.PremierDepart && sol != null &&
            sol.CommencerUkemi(ukemiChute, directionUkemi.Value))
        {
            TerminerChute();
            return;
        }

        // Après la fenêtre d'ukemi, la garde et les directions commandent le relevé ordinaire.
        if (tick < tickReception) return;

        TerminerChute();
        if (positionChute.HasValue) sol?.Tomber(positionChute.Value);
    }

    public void BloquerCoup(CombatAction action, AttackHeight hauteur, bool accroupi, float duree, Vector2Int riposteAnticipee = default)
    {
        EnChuteALImpact = false;
        VarianteRebond = 0;

        int tick = TickCombat;
        int fin = tick + EnTicks(duree);
        int depart = tick + riposteAnticipee.y;
        tickPremierAppuiRiposte = tick + Mathf.Max(0, riposteAnticipee.x);
        tickDepartRiposte = depart > tickPremierAppuiRiposte && depart >= tickFinBlocage && depart <= fin ? depart : 0;
        tickFinBlocage = Mathf.Max(tickFinBlocage, fin);

        EnregistrerImpact(action, hauteur, accroupi);
    }

    public void ActualiserSortieBlocage(bool riposteMemorisee, bool gardeMaintenue)
    {
        if (tickDepartRiposte == 0 || TickCombat < tickDepartRiposte) return;

        // À la fin de la fenêtre, une riposte part tout de suite et une garde maintenue reprend au tick suivant.
        if (riposteMemorisee) tickFinBlocage = tickDepartRiposte;
        else if (gardeMaintenue) tickFinBlocage = Mathf.Min(tickFinBlocage, tickDepartRiposte + 1);
        tickDepartRiposte = 0;
    }

    private void TerminerChute()
    {
        tickFinHitstun = 0;
        chute = false;
        directionUkemi = null;
    }

    private static int EnTicks(float secondes) =>
        Mathf.CeilToInt(Mathf.Max(0f, secondes) / Time.fixedDeltaTime - 0.0001f);

    private void EnregistrerImpact(CombatAction action, AttackHeight hauteur, bool accroupi)
    {
        ActionImpact = action;
        HauteurImpact = hauteur;
        AccroupiALImpact = accroupi;
        NumeroImpact++;
    }

    public void Reinitialiser()
    {
        sol?.Reinitialiser();
        TerminerChute();
        ukemiChute = null;
        EnChuteALImpact = false;
        VarianteRebond = 0;
        tickFinBlocage = 0;
        tickDepartRiposte = 0;
    }
}