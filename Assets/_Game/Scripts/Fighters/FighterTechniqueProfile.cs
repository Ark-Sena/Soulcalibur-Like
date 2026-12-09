using System;
using UnityEngine;

public enum PostureArme { Normale, Relic, Mist, HalfMoonDeath, FullMoonDeath }

[Flags]
public enum TouchesCombat { Aucune = 0, A = 1, B = 2, K = 4, G = 8 }

[Flags]
public enum DirectionsCombat
{
    Toutes = 0, BasArriere = 1 << 1, Bas = 1 << 2, BasAvant = 1 << 3,
    Arriere = 1 << 4, Neutre = 1 << 5, Avant = 1 << 6,
    HautArriere = 1 << 7, Haut = 1 << 8, HautAvant = 1 << 9
}

public enum GesteCombat { Appui, Course, QuartDeCercle, DemiCercle, Direction, Maintien, Relachement }

[CreateAssetMenu(menuName = "Combat/Commandes techniques")]
public sealed class FighterTechniqueProfile : ScriptableObject
{
    [Serializable]
    public struct Commande
    {
        public CombatAction coup;
        public PostureArme posture;
        public GesteCombat geste;
        public DirectionsCombat directions;
        public TouchesCombat touches;
        public bool pendantAttaque;
        public CombatAction precedent;
        [Tooltip("Ticks depuis le début du coup précédent, bornes incluses.")]
        public Vector2Int fenetre;
        [Tooltip("Premier tick où la suite peut remplacer le geste précédent.")]
        public int depart;
    }

    [Tooltip("En cas de recouvrement, placer la commande la plus spécifique en premier.")]
    [SerializeField] private Commande[] commandes = Array.Empty<Commande>();

    public bool Essayer(FighterCommandHistory historique, FighterCombat combat, bool debout,
        TouchesCombat appuis, TouchesCombat tenues, int tick)
    {
        foreach (Commande commande in commandes)
        {
            if (!ContexteValide(commande, combat, debout)) continue;
            if (!DirectionAutorisee(commande.directions, historique.Direction)) continue;
            if (!historique.Correspond(commande, appuis, tenues, tick, combat.TickAttaque)) continue;
            if (combat.EssayerTechnique(commande)) return true;
        }
        return false;
    }

    private static bool ContexteValide(Commande commande, FighterCombat combat, bool debout)
    {
        if (!commande.pendantAttaque)
            return debout && combat.Posture == commande.posture;

        return combat.AttaqueEnCours && !combat.DeuxiemeHorizontale &&
            combat.AttaqueActuelle == commande.precedent &&
            combat.TickAttaque >= commande.fenetre.x && combat.TickAttaque <= commande.fenetre.y;
    }

    private static bool DirectionAutorisee(DirectionsCombat autorisees, int directionPave) =>
        autorisees == DirectionsCombat.Toutes || ((int)autorisees & (1 << directionPave)) != 0;
}