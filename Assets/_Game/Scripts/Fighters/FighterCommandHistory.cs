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
        int appuis = (int)(tenues & ~precedentes);
        relachees = precedentes & ~tenues;
        for (int i = 0; i < debutBoutons.Length; i++)
            if ((appuis & (1 << i)) != 0) debutBoutons[i] = tick;
        precedentes = tenues;
    }

    public bool Correspond(FighterTechniqueProfile.Commande commande, TouchesCombat appuis,
        TouchesCombat tenues, int tick, int tickAttaque)
    {
        if (commande.geste == GesteCombat.Direction) return DirectionChangee;
        if (commande.geste == GesteCombat.Relachement) return (relachees & commande.touches) != 0;
        if (commande.geste == GesteCombat.Maintien)
        {
            if ((tenues & commande.touches) != commande.touches) return false;
            for (int i = 0; i < debutBoutons.Length; i++)
                if (((int)commande.touches & (1 << i)) != 0 && debutBoutons[i] > tick - tickAttaque + 1) return false;
            return true;
        }
        if ((appuis & commande.touches) == 0 || ((tenues | appuis) & commande.touches) != commande.touches) return false;
        // Un bouton déjà maintenu depuis plusieurs ticks ne crée pas une nouvelle combinaison.
        if (!commande.pendantAttaque)
            for (int i = 0; i < debutBoutons.Length; i++)
                if (((int)(commande.touches & ~appuis) & (1 << i)) != 0 && tick - debutBoutons[i] > 1) return false;
        return commande.geste switch
        {
            GesteCombat.Course => Direction != 5 && (tick - dernierChangement >= 10 ||
                (nombre >= 3 && directions[1] == 5 && directions[2] == Direction && tick - instants[2] <= 12)),
            GesteCombat.QuartDeCercle => nombre >= 3 && Direction == 6 && directions[1] == 3 &&
                directions[2] == 2 && tick - instants[2] <= 16,
            GesteCombat.DemiCercle => nombre >= 5 && Direction == 4 && directions[1] == 1 &&
                directions[2] == 2 && directions[3] == 3 && directions[4] == 6 && tick - instants[4] <= 24,
            _ => true
        };
    }
}
