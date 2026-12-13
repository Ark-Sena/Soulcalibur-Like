using System;

// Les directions sont exprimées comme sur le pavé numérique, face à l'adversaire.
public sealed class FighterCommandHistory
{
    private readonly int[] directions = new int[6];
    private readonly int[] instants = new int[6];
    private readonly int[] debutBoutons = new int[4];
    private int nombre;
    private int dernierChangement;
    private TouchesCombat precedentes;
    private TouchesCombat relachees;

    public int Direction => nombre == 0 ? 5 : directions[0];
    public bool DirectionChangee { get; private set; }

    public void Reinitialiser()
    {
        nombre = 0;
        precedentes = TouchesCombat.Aucune;
        relachees = TouchesCombat.Aucune;
        DirectionChangee = false;
        Array.Clear(debutBoutons, 0, debutBoutons.Length);
    }

    public void Observer(int direction, TouchesCombat tenues, int tick)
    {
        DirectionChangee = direction != Direction;
        if (DirectionChangee || nombre == 0)
        {
            int n = Math.Min(nombre, directions.Length - 1);
            Array.Copy(directions, 0, directions, 1, n);
            Array.Copy(instants, 0, instants, 1, n);
            directions[0] = direction;
            instants[0] = dernierChangement = tick;
            nombre = n + 1;
        }

        TouchesCombat nouveauxAppuis = tenues & ~precedentes;
        relachees = precedentes & ~tenues;
        for (int i = 0; i < debutBoutons.Length; i++)
        {
            if (ContientBouton(nouveauxAppuis, i))
                debutBoutons[i] = tick;
        }
        precedentes = tenues;
    }

    public bool Correspond(FighterTechniqueProfile.Commande commande, TouchesCombat appuis,
        TouchesCombat tenues, int tick, int tickAttaque)
    {
        if (commande.geste == GesteCombat.Direction) return DirectionChangee;
        if (commande.geste == GesteCombat.Relachement) return ContientAuMoinsUne(relachees, commande.touches);
        if (commande.geste == GesteCombat.Maintien) return EstMaintienValide(commande.touches, tenues, tick, tickAttaque);

        if (!ContientAuMoinsUne(appuis, commande.touches) || !ContientToutes(tenues | appuis, commande.touches))
            return false;

        // Un bouton déjà maintenu depuis plusieurs ticks ne crée pas une nouvelle combinaison.
        if (!commande.pendantAttaque && !TouchesDejaTenuesRecentes(commande.touches & ~appuis, tick))
            return false;

        return GesteDirectionnelReconnu(commande.geste, tick);
    }

    private bool EstMaintienValide(TouchesCombat requises, TouchesCombat tenues, int tick, int tickAttaque)
    {
        if (!ContientToutes(tenues, requises)) return false;

        int debutMax = tick - tickAttaque + 1;
        for (int i = 0; i < debutBoutons.Length; i++)
        {
            if (ContientBouton(requises, i) && debutBoutons[i] > debutMax)
                return false;
        }
        return true;
    }

    private bool TouchesDejaTenuesRecentes(TouchesCombat dejaTenues, int tick)
    {
        for (int i = 0; i < debutBoutons.Length; i++)
        {
            if (ContientBouton(dejaTenues, i) && tick - debutBoutons[i] > 1)
                return false;
        }
        return true;
    }

    private bool GesteDirectionnelReconnu(GesteCombat geste, int tick) => geste switch
    {
        GesteCombat.Course => EstEnCourse(tick),
        GesteCombat.QuartDeCercle => nombre >= 3 && Direction == 6 && directions[1] == 3 &&
            directions[2] == 2 && tick - instants[2] <= 16,
        GesteCombat.DemiCercle => nombre >= 5 && Direction == 4 && directions[1] == 1 &&
            directions[2] == 2 && directions[3] == 3 && directions[4] == 6 && tick - instants[4] <= 24,
        _ => true
    };

    private bool EstEnCourse(int tick)
    {
        if (Direction == 5) return false;
        bool maintienLong = tick - dernierChangement >= 10;
        bool doubleAppui = nombre >= 3 && directions[1] == 5 && directions[2] == Direction && tick - instants[2] <= 12;
        return maintienLong || doubleAppui;
    }

    private static bool ContientBouton(TouchesCombat masque, int indexBouton) =>
        ((int)masque & (1 << indexBouton)) != 0;

    private static bool ContientAuMoinsUne(TouchesCombat masque, TouchesCombat cibles) =>
        (masque & cibles) != TouchesCombat.Aucune;

    private static bool ContientToutes(TouchesCombat masque, TouchesCombat cibles) =>
        (masque & cibles) == cibles;
}