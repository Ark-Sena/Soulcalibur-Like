using System;
using UnityEngine;
using UnityEngine.Serialization;

// Réglages de combat d'un personnage ; les clips restent dans son Animator.
[CreateAssetMenu(menuName = "Combat/Profil des attaques")]
public sealed class FighterAttackProfile : ScriptableObject
{
    public enum Reception { Dos, Ventre, Debout }

    [Flags]
    public enum Trajectoire { Aucune = 0, Laterale = 1, Descendante = 2, Montante = 4, Estoc = 8 }

    [Serializable]
    public struct Parade
    {
        public Trajectoire trajectoires;
        public bool coupsBasInclus;
        [Tooltip("Premier et dernier ticks où le geste peut dévier une frappe, à 50 Hz.")]
        public Vector2Int fenetre;
        [Tooltip("Riposte à deux personnages déclenchée par la parade, si le coup en prévoit une.")]
        public FighterThrowProfile riposte;

        public bool Intercepte(Attaque entrante, int tick) =>
            (trajectoires & entrante.trajectoire) != 0 && (coupsBasInclus || entrante.hauteur != AttackHeight.Low) &&
            tick >= fenetre.x && tick <= fenetre.y;
    }

    [Serializable]
    public struct Relance
    {
        [Min(0)] public int dernierTick;
        public AnimationClip clip;
        public Reception reception;

        public PostureAuSol? PostureFinale => reception switch
        {
            Reception.Debout => null,
            Reception.Ventre => PostureAuSol.Ventre,
            _ => PostureAuSol.Dos
        };
    }

    [Serializable]
    public struct ToucheEnChute
    {
        public bool retombeSurLeVentre;
        [Tooltip("Pour une suite, premier coup qui doit avoir fait tomber la cible.")]
        public CombatAction chutePrealable;
        [Tooltip("Après un lanceur, variantes de l’Animator par dernier tick de contact croissant.")]
        public Relance[] relances;
        [Tooltip("Dégâts de cette réaction aérienne. Zéro laisse la chute en cours se poursuivre.")]
        [Min(0)] public int degats;
        [Min(0f)] public float hitstun;
        [Min(0f)] public float recul;
        [Range(-180f, 180f)] public float angle;

        public bool ApresLanceur => relances != null && relances.Length > 0;

        // Zéro utilise la réaction habituelle. Après la dernière fenêtre, le coup passe au-dessus.
        public int VarianteAuTick(int tick)
        {
            if (tick < 0 || !ApresLanceur) return 0;
            for (int i = 0; i < relances.Length; i++)
                if (tick <= relances[i].dernierTick) return relances[i].clip != null ? i + 1 : 0;
            return -1;
        }
    }

    [Serializable]
    public struct Attaque
    {
        [Tooltip("Posture disponible après cette attaque, si elle mène à une technique.")]
        public PostureArme postureFinale;
        [Tooltip("Spécial : la garde debout et la garde accroupie peuvent bloquer ce coup.")]
        public AttackHeight hauteur;
        [Tooltip("Parties du corps et du katana actives pendant cette frappe.")]
        public GroupeFrappe zones;
        [Tooltip("Déplacement cumulé vers l'avant en mètres, selon le temps depuis le début du coup (secondes).")]
        public AnimationCurve avance;
        [Tooltip("Déplacement cumulé vers la droite en mètres. Laisser vide pour un trajet droit.")]
        public AnimationCurve lateral;
        [Tooltip("Rotation maximale vers la cible pendant la préparation, en degrés par seconde. Zéro verrouille la direction.")]
        [Min(0f)] public float suiviAuDemarrage;
        [Tooltip("Rattrape une fraction de l'angle restant à chaque tick de préparation, comme sur le A,A.")]
        public bool suiviProgressif;
        [Tooltip("Nombre de ticks de suivi au début du coup. Zéro utilise toute la préparation.")]
        [Min(0)] public int ticksDeSuivi;
        [Min(0)] public int degats;
        [Min(0f)] public float startup;
        [Tooltip("Dégâts sur un adversaire couché. Zéro si le coup passe au-dessus.")]
        [Min(0)] public int degatsAuSol;
        [Min(0f)] public float active;
        [Tooltip("Nombre de ticks actifs avant que la frappe puisse atteindre une garde basse. Zéro autorise le premier tick.")]
        [Min(0)] public int delaiContactGardeBasse;
        [Tooltip("Tick à 50 Hz de la deuxième frappe du même geste. Zéro pour un seul impact.")]
        [Min(0)] public int tickSecondeFrappe;
        public CombatAction secondeFrappe;
        [Tooltip("Prise déclenchée par une touche sur une cible debout, selon sa posture.")]
        public FighterThrowProfile priseSurTouche;
        public Trajectoire trajectoire;
        public bool imparable;
        public Parade parade;
        [Min(0f)] public float recovery;
        [Tooltip("Premier tick à 50 Hz où le prochain bouton peut être mémorisé.")]
        [Min(0)] public int premierAppuiSuivant;
        [Tooltip("Premier tick à 50 Hz où le prochain coup peut partir. Zéro utilise la fin de récupération.")]
        [Min(0)] public int departCoupSuivant;
        [Tooltip("Premier tick à 50 Hz où le prochain bouton au neutre donne un coup debout. Zéro si le coup finit debout.")]
        [Min(0)] public int retourDeboutAuTick;
        [Tooltip("Durées de réaction en secondes.")]
        [Min(0f)] public float hitstun;
        [Tooltip("Durée si la cible est accroupie. Zéro reprend le hitstun ordinaire.")]
        [Min(0f)] public float hitstunAccroupi;
        [Min(0f)] public float blockstun;
        [Tooltip("À 50 Hz depuis le blocage, X donne le premier appui mémorisé et Y le départ de la riposte. Laisser (0, 0) pour une garde ordinaire.")]
        public Vector2Int riposteAnticipee;
        [Tooltip("Distance de poussée au sol, en mètres avant collision.")]
        [Min(0f)] public float reculTouche;
        [Tooltip("Distance totale partagée entre les combattants au blocage.")]
        [Min(0f)] public float reculBlocage;
        [Tooltip("Angle de poussée en degrés Unity par rapport à l'avant de l'attaquant.")]
        [Range(-180f, 180f)] public float angleRecul;
        [FormerlySerializedAs("blocageDansAxe")]
        [Tooltip("Utilise un angle différent quand l'adversaire bloque.")]
        public bool angleBlocageSpecifique;
        [Range(-180f, 180f)] public float angleBlocage;
        [Tooltip("Oriente la poussée depuis l'attaquant vers la cible. Sinon, utilise l'avant de l'attaquant.")]
        public bool reculRadial;
        [Tooltip("Autorise une sortie du ring sur une touche. Les blocages restent dans le ring.")]
        public bool peutEjecter;
        public bool faitChuter;
        [Tooltip("Position au sol après une chute infligée à une cible sur ses appuis.")]
        public PostureAuSol postureApresChute;
        [Tooltip("Après la chute, une cible touchée accroupie se rétablit directement sur ses pieds.")]
        public bool retablitAccroupi;
        [Tooltip("Ce coup soulève la cible et ouvre les fenêtres de relance de ses adversaires.")]
        public bool lanceur;
        [Tooltip("Récupération rapide accessible après cette chute, si elle existe.")]
        public FighterUkemiProfile ukemi;
        public ToucheEnChute toucheEnChute;
    }

    [Header("Attaques debout et pied bas")]
    [SerializeField] private Attaque horizontal;
    [SerializeField] private Attaque vertical;
    [SerializeField] private Attaque kick;
    [Tooltip("1K : diagonale bas-arrière et pied.")]
    [SerializeField] private Attaque piedBas;

    [Serializable]
    public struct CoupsParPosture
    {
        public Attaque horizontale;
        public Attaque verticale;
        public Attaque pied;
    }

    [Header("Après une garde basse")]
    [SerializeField] private CoupsParPosture accroupi;
    [SerializeField] private CoupsParPosture enSeRelevant;

    [Header("Deuxième horizontale (A,A)")]
    [SerializeField] private Attaque deuxiemeHorizontale;
    [Tooltip("Premier et dernier ticks acceptés pour le deuxième appui, depuis le premier A (50 Hz).")]
    [SerializeField] private Vector2Int fenetreAppuiAA;
    [Tooltip("Premier tick où le deuxième coup peut commencer, depuis le premier A (50 Hz).")]
    [SerializeField, Min(1)] private int departAA;

    [Serializable]
    public struct CoupNomme
    {
        public CombatAction action;
        public Attaque coup;
    }

    [Serializable]
    public struct Enchainement
    {
        public CombatAction premierCoup;
        [Tooltip("Bouton du deuxième appui, indépendamment de la direction du stick.")]
        public CombatAction bouton;
        public CombatAction deuxiemeCoup;
        [Tooltip("Premier et dernier ticks où le deuxième appui est accepté, à 50 Hz.")]
        public Vector2Int fenetreAppui;
        [Min(0)] public int departAuTick;
    }

    [Header("Coups directionnels et secondes frappes")]
    [SerializeField] private CoupNomme[] autresCoups = Array.Empty<CoupNomme>();
    [SerializeField] private Enchainement[] suites = Array.Empty<Enchainement>();

    public Attaque DeuxiemeHorizontale => deuxiemeHorizontale;
    public int DepartAA => departAA;

    public bool AccepteDeuxiemeAppui(int tick)
    {
        return deuxiemeHorizontale.active > 0f && tick >= fenetreAppuiAA.x && tick <= fenetreAppuiAA.y;
    }

    public bool TrouverSuite(CombatAction premier, CombatAction bouton, int tick, out Enchainement suite)
    {
        if (premier == CombatAction.Horizontal && bouton == CombatAction.Horizontal && AccepteDeuxiemeAppui(tick))
        {
            suite = new Enchainement { deuxiemeCoup = CombatAction.HorizontaleSuite, departAuTick = departAA };
            return true;
        }
        foreach (Enchainement candidate in suites)
        {
            if (candidate.premierCoup == premier && candidate.bouton == bouton &&
                tick >= candidate.fenetreAppui.x && tick <= candidate.fenetreAppui.y)
            {
                suite = candidate;
                return true;
            }
        }
        suite = default;
        return false;
    }

    public Attaque Pour(CombatAction action)
    {
        switch (action)
        {
            case CombatAction.Horizontal: return horizontal;
            case CombatAction.Vertical: return vertical;
            case CombatAction.Kick: return kick;
            case CombatAction.HorizontaleSuite: return deuxiemeHorizontale;
            case CombatAction.PiedBas: return piedBas;
            case CombatAction.HorizontaleAccroupie: return accroupi.horizontale;
            case CombatAction.VerticaleAccroupie: return accroupi.verticale;
            case CombatAction.PiedAccroupi: return accroupi.pied;
            case CombatAction.HorizontaleRelevee: return enSeRelevant.horizontale;
            case CombatAction.VerticaleRelevee: return enSeRelevant.verticale;
            case CombatAction.PiedReleve: return enSeRelevant.pied;
        }
        foreach (CoupNomme entree in autresCoups)
            if (entree.action == action) return entree.coup;
        return default;
    }
}
