using System;
using UnityEngine;

// Les courbes donnent une distance cumulée en mètres. Unity interpole entre les mesures PAL.
[DisallowMultipleComponent]
public sealed class FighterModel : MonoBehaviour
{
    [Serializable]
    public sealed class Trajet
    {
        [SerializeField] private AnimationCurve lateral = new();
        [SerializeField] private AnimationCurve avance = new();
        [Tooltip("Vitesse latérale et avant après la dernière clé, en mètres par seconde.")]
        [SerializeField] private Vector2 vitesseContinue;

        public float Duree => Mathf.Max(Fin(lateral), Fin(avance));

        private static float Fin(AnimationCurve courbe) => courbe.length == 0 ? 0f : courbe[courbe.length - 1].time;

        public Vector2 Position(float secondes)
        {
            return new Vector2(Distance(lateral, vitesseContinue.x, secondes),
                Distance(avance, vitesseContinue.y, secondes));
        }

        private static float Distance(AnimationCurve courbe, float vitesse, float secondes)
        {
            if (courbe.length == 0) return vitesse * secondes;
            float fin = Fin(courbe);
            return courbe.Evaluate(Mathf.Min(secondes, fin)) + vitesse * Mathf.Max(0f, secondes - fin);
        }
    }

    [Header("Direction maintenue")]
    [SerializeField] private Trajet avant = new();
    [SerializeField] private Trajet arriere = new();
    [SerializeField] private Trajet cote = new();
    [SerializeField] private Trajet diagonaleAvant = new();
    [SerializeField] private Trajet diagonaleArriere = new();
    [Header("Course sur un double appui")]
    [SerializeField] private Trajet doubleAvant = new();
    [SerializeField] private Trajet doubleArriere = new();

    [Header("Pas bref au relâchement")]
    [SerializeField] private Trajet pasAvant = new();
    [SerializeField] private Trajet pasArriere = new();
    [SerializeField] private Trajet pasCote = new();

    [Header("Freinage après un maintien")]
    [SerializeField] private Trajet freinDepartAvant = new();
    [SerializeField] private Trajet freinDepartArriere = new();
    [SerializeField] private Trajet freinAvant = new();
    [SerializeField] private Trajet freinArriere = new();
    [SerializeField] private Trajet freinPasCote = new();
    [SerializeField] private Trajet freinCote = new();
    [SerializeField] private Trajet freinContactAvant = new();
    [SerializeField] private Trajet freinContactCote = new();

    public Trajet Maintien(Vector2 direction, bool doubleAppui)
    {
        if (doubleAppui) return direction.y > 0f ? doubleAvant : doubleArriere;
        if (direction.x == 0f) return direction.y > 0f ? avant : arriere;
        if (direction.y == 0f) return cote;
        return direction.y > 0f ? diagonaleAvant : diagonaleArriere;
    }

    // Durées observées à 50 Hz entre le premier appui et le retour au neutre.
    public Trajet Relachement(Vector2 direction, int ticks, bool auContact, out bool bref)
    {
        if (direction.x != 0f)
        {
            bref = ticks < 10;
            if (bref) return pasCote;
            if (auContact && ticks > 22) return freinContactCote;
            return ticks <= 22 ? freinPasCote : freinCote;
        }
        if (direction.y > 0f)
        {
            bref = ticks < 22;
            if (bref) return pasAvant;
            if (auContact) return freinContactAvant;
            return ticks <= 38 ? freinDepartAvant : freinAvant;
        }
        bref = ticks < 24;
        if (bref) return pasArriere;
        return ticks <= 40 ? freinDepartArriere : freinArriere;
    }
}
