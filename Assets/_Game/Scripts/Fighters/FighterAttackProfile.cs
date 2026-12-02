using System;
using UnityEngine;

// Réglages de combat d'un personnage ; les clips restent dans son Animator.
[CreateAssetMenu(menuName = "Combat/Profil des attaques")]
public sealed class FighterAttackProfile : ScriptableObject
{
    [Serializable]
    public struct Attaque
    {
        public AttackHeight hauteur;
        [Tooltip("Distance maximale entre les deux combattants au moment de la frappe, en mètres.")]
        [Min(0f)] public float portee;
        [Tooltip("Distance supplémentaire à laquelle la frappe rencontre la garde, en mètres.")]
        [Min(0f)] public float allongeSurGarde;
        [Tooltip("Ouverture totale du secteur devant le combattant, en degrés (réglage provisoire).")]
        [Range(0f, 180f)] public float ouverture;
        [Tooltip("Déplacement cumulé vers l'avant en mètres, selon le temps depuis le début du coup (secondes).")]
        public AnimationCurve avance;
        [Min(0)] public int degats;
        [Min(0f)] public float startup;
        [Min(0f)] public float active;
        [Min(0f)] public float recovery;
        [Tooltip("Durées de réaction en secondes.")]
        [Min(0f)] public float hitstun;
        [Min(0f)] public float blockstun;
        [Tooltip("Distance de poussée au sol, en mètres avant collision.")]
        [Min(0f)] public float reculTouche;
        [Tooltip("Distance totale partagée entre les combattants au blocage.")]
        [Min(0f)] public float reculBlocage;
        [Tooltip("Angle de poussée en degrés Unity par rapport à l'avant de l'attaquant.")]
        [Range(-180f, 180f)] public float angleRecul;
        [Tooltip("Garde un angle de poussée de zéro quand le coup est bloqué.")]
        public bool blocageDansAxe;
        [Tooltip("Oriente la poussée depuis l'attaquant vers la cible. Sinon, utilise l'avant de l'attaquant.")]
        public bool reculRadial;
        [Tooltip("Autorise une sortie du ring sur une touche. Les blocages restent dans le ring.")]
        public bool peutEjecter;
    }

    [Header("Timings provisoires (secondes)")]
    [SerializeField] private Attaque horizontal = new Attaque { portee = 1.6f, ouverture = 180f };
    [SerializeField] private Attaque vertical = new Attaque { portee = 1.6f, ouverture = 30f };
    [SerializeField] private Attaque kick = new Attaque { portee = 1.6f, ouverture = 180f };
    [Tooltip("1K : diagonale bas-arrière et pied.")]
    [SerializeField] private Attaque piedBas;

    [Header("Deuxième horizontale (A,A)")]
    [SerializeField] private Attaque deuxiemeHorizontale;
    [Tooltip("Premier et dernier ticks acceptés pour le deuxième appui, depuis le premier A (50 Hz).")]
    [SerializeField] private Vector2Int fenetreAppuiAA;
    [Tooltip("Premier tick où le deuxième coup peut commencer, depuis le premier A (50 Hz).")]
    [SerializeField, Min(1)] private int departAA;

    public Attaque DeuxiemeHorizontale => deuxiemeHorizontale;
    public int DepartAA => departAA;

    public bool AccepteDeuxiemeAppui(int tick)
    {
        return deuxiemeHorizontale.active > 0f && tick >= fenetreAppuiAA.x && tick <= fenetreAppuiAA.y;
    }

    public Attaque Pour(CombatAction action)
    {
        switch (action)
        {
            case CombatAction.Horizontal: return horizontal;
            case CombatAction.Vertical: return vertical;
            case CombatAction.Kick: return kick;
            case CombatAction.PiedBas: return piedBas;
            default: throw new ArgumentOutOfRangeException(nameof(action));
        }
    }
}
