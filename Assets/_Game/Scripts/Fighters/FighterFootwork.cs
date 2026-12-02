using UnityEngine;

// Valeurs du paramètre entier « Pas » dans l'Animator de Mitsurugi.
public enum PasCombat { Marche, CourseAvant, CourseArriere, PasGauche, PasDroit }

// Un retour au neutre est nécessaire pour compter un nouvel appui.
public sealed class FighterFootwork
{
    private const float DureeAppuiLateral = 0.1f;
    private const float DebutGardePasBref = 0.24f;

    private readonly FighterModel modele;
    private readonly float delaiDoubleAppui;
    private Vector2 precedente;
    private Vector2 premierAppui;
    private float tempsDepuisAppui;
    private float tempsPasLateral;

    public PasCombat Pas { get; private set; }
    private bool PasLateral => Pas == PasCombat.PasGauche || Pas == PasCombat.PasDroit;
    public bool AccepteGarde => !PasLateral || tempsPasLateral >= DebutGardePasBref;

    public FighterFootwork(FighterModel modele, float delaiDoubleAppui)
    {
        this.modele = modele;
        this.delaiDoubleAppui = delaiDoubleAppui;
    }

    public void Reinitialiser(Vector2 direction = default)
    {
        Pas = PasCombat.Marche;
        precedente = direction;
        premierAppui = Vector2.zero;
        tempsDepuisAppui = 0f;
    }

    public Vector2 Avancer(Vector2 direction, Vector2 vitesseMarche, float dt)
    {
        if (dt <= 0f) return Vector2.zero;
        if (direction != precedente) ChangerDirection(direction);
        tempsDepuisAppui += dt;

        if (Pas == PasCombat.CourseAvant) return direction * (modele.VitesseCourseAvant * dt);
        if (Pas == PasCombat.CourseArriere) return direction * (modele.VitesseCourseArriere * dt);
        if (PasLateral) return AvancerPasLateral(dt);

        // Le relâchement d'un appui bref déclenche le pas. Un appui tenu devient une marche.
        if (direction.x != 0f && direction.y == 0f && direction == premierAppui)
            dt = Mathf.Clamp(tempsDepuisAppui - DureeAppuiLateral, 0f, dt);
        return vitesseMarche * dt;
    }

    private void ChangerDirection(Vector2 direction)
    {
        Pas = PasCombat.Marche;
        if (direction == Vector2.zero)
        {
            if (precedente == premierAppui && precedente.y == 0f && tempsDepuisAppui <= DureeAppuiLateral &&
                modele.TrajetPasLateral != null && modele.TrajetPasLateral.length >= 2)
            {
                Pas = precedente.x < 0f ? PasCombat.PasGauche : PasCombat.PasDroit;
                tempsPasLateral = 0f;
            }
        }
        else
        {
            bool depuisNeutre = precedente == Vector2.zero;
            bool doubleAppui = depuisNeutre && direction.x == 0f &&
                direction == premierAppui && tempsDepuisAppui <= delaiDoubleAppui;
            premierAppui = depuisNeutre && !doubleAppui ? direction : Vector2.zero;
            tempsDepuisAppui = 0f;
            if (doubleAppui) Pas = direction.y > 0f ? PasCombat.CourseAvant : PasCombat.CourseArriere;
        }
        precedente = direction;
    }

    private Vector2 AvancerPasLateral(float dt)
    {
        AnimationCurve trajet = modele.TrajetPasLateral;
        float fin = trajet[trajet.length - 1].time;
        float suivant = Mathf.Min(tempsPasLateral + dt, fin);
        Vector2 cote = Pas == PasCombat.PasGauche ? Vector2.left : Vector2.right;
        float distance = trajet.Evaluate(suivant) - trajet.Evaluate(tempsPasLateral);
        tempsPasLateral = suivant;
        if (suivant >= fin) Pas = PasCombat.Marche;
        return cote * distance;
    }
}
