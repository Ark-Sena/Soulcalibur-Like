// Interprète le résultat de manche pour l'interface et l'annonceur.
internal readonly struct FinManchePresentation
{
    public bool SortieDuRing { get; }
    public bool Ko { get; }
    public bool DoubleKo { get; }
    public bool TempsEcoule { get; }
    public bool Egalite { get; }
    public bool VictoireParfaite { get; }

    public FinManchePresentation(BattleManager gestionnaire, FighterHealth bleu, FighterHealth rouge)
    {
        bool bleuKo = bleu != null && !bleu.EstVivant;
        bool rougeKo = rouge != null && !rouge.EstVivant;
        bool bleuSorti = EstSortiDuRing(bleu);
        bool rougeSorti = EstSortiDuRing(rouge);
        bool bleuElimine = bleuKo || bleuSorti;
        bool rougeElimine = rougeKo || rougeSorti;
        bool victoireBleue = !bleuElimine && (rougeElimine || (bleu != null && rouge != null && bleu.PointsVie > rouge.PointsVie));
        bool victoireRouge = !rougeElimine && (bleuElimine || (bleu != null && rouge != null && rouge.PointsVie > bleu.PointsVie));

        SortieDuRing = bleuSorti || rougeSorti;
        Ko = bleuKo || rougeKo;
        DoubleKo = bleuKo && rougeKo;
        TempsEcoule = !SortieDuRing && !Ko && gestionnaire != null && gestionnaire.SecondesRestantes <= 0;
        Egalite = !victoireBleue && !victoireRouge;
        VictoireParfaite = !SortieDuRing &&
            ((bleuKo && PleineVie(rouge)) || (rougeKo && PleineVie(bleu)));
    }

    private static bool EstSortiDuRing(FighterHealth combattant) => combattant != null &&
        combattant.TryGetComponent(out FighterRingOut sortie) && sortie.EstSortiDuRing;

    private static bool PleineVie(FighterHealth combattant) => combattant != null && combattant.EstVivant &&
        combattant.PointsVie == combattant.PointsVieMaximum;
}
