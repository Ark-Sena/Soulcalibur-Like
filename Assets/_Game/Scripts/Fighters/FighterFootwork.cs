using UnityEngine;

// Valeurs du paramètre « Pas » dans l'Animator de Mitsurugi.
public enum PasCombat { Marche, CourseAvant, CourseArriere, PasGauche, PasDroit }

public sealed class FighterFootwork
{
    private const int DebutCourse = 11;
    private const int DebutGardePasBref = 12;
    private const float Tick = 1f / 50f;

    private readonly FighterModel modele;
    private readonly float delaiDoubleAppui;
    private Vector2 entree;
    private Vector2 dernierAppui;
    private double horloge;
    private double instantAppui = double.NegativeInfinity;
    private int tickTrajet;
    private bool courseImmediate;
    private float signeLateral;
    private FighterModel.Trajet trajet;

    public PasCombat Pas { get; private set; }
    public bool AccepteGarde => (Pas != PasCombat.PasGauche && Pas != PasCombat.PasDroit) ||
        tickTrajet >= DebutGardePasBref;

    public FighterFootwork(FighterModel modele, float delaiDoubleAppui)
    {
        this.modele = modele;
        this.delaiDoubleAppui = delaiDoubleAppui;
    }

    public void Reinitialiser()
    {
        entree = dernierAppui = Vector2.zero;
        instantAppui = double.NegativeInfinity;
        horloge = 0d;
        tickTrajet = 0;
        courseImmediate = false;
        trajet = null;
        Pas = PasCombat.Marche;
    }

    public Vector2 Avancer(Vector2 direction, bool auContact)
    {
        if (direction != entree) ChangerDirection(direction, auContact);
        horloge += Tick;
        if (trajet == null) return Vector2.zero;

        if (entree.x == 0f && entree.y != 0f && (courseImmediate || tickTrajet >= DebutCourse))
            Pas = entree.y > 0f ? PasCombat.CourseAvant : PasCombat.CourseArriere;

        float debut = tickTrajet * Tick;
        tickTrajet++;
        Vector2 pas = trajet.Position(tickTrajet * Tick) - trajet.Position(debut);
        pas.x *= signeLateral;
        if (entree == Vector2.zero && tickTrajet * Tick >= trajet.Duree)
        {
            trajet = null;
            Pas = PasCombat.Marche;
        }
        return pas;
    }

    private void ChangerDirection(Vector2 direction, bool auContact)
    {
        Pas = PasCombat.Marche;
        if (courseImmediate) tickTrajet += DebutCourse;
        courseImmediate = false;
        if (direction == Vector2.zero)
        {
            bool lateral = entree.x != 0f;
            trajet = modele.Relachement(entree, tickTrajet, auContact, out bool bref);
            if (bref && lateral)
                Pas = entree.x < 0f ? PasCombat.PasGauche : PasCombat.PasDroit;
            // Après le départ en course, seul le reste du pas longitudinal est joué.
            tickTrajet = bref && !lateral ? Mathf.Max(0, tickTrajet - DebutCourse) : 0;
        }
        else
        {
            bool depuisNeutre = entree == Vector2.zero;
            courseImmediate = depuisNeutre && direction.x == 0f && direction == dernierAppui &&
                horloge - instantAppui <= delaiDoubleAppui;
            trajet = modele.Maintien(direction, courseImmediate);
            signeLateral = Mathf.Sign(direction.x);
            // Changer de direction en pleine course conserve la progression du départ.
            if (depuisNeutre) tickTrajet = 0;
            // Une inversion latérale tenue rejoint directement la boucle du pas opposé.
            else if (direction.y == 0f && direction == -entree && tickTrajet > 22) tickTrajet = 22;
            dernierAppui = depuisNeutre ? direction : Vector2.zero;
            instantAppui = horloge;
        }
        entree = direction;
    }
}
