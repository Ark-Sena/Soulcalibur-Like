// Interprète le résultat de manche pour l'interface et l'annonceur.
internal readonly struct FinManchePresentation
{
    public bool SortieDuRing { get; }
    public bool Ko { get; }
    public bool DoubleKo { get; }
    public bool TempsEcoule { get; }
    public bool VictoireParfaite { get; }

    public FinManchePresentation(BattleManager gestionnaire, FighterHealth bleu, FighterHealth rouge)
    {
        bool bleuKo = bleu != null && !bleu.EstVivant;
        bool rougeKo = rouge != null && !rouge.EstVivant;
        SortieDuRing = EstSortiDuRing(bleu) || EstSortiDuRing(rouge);
        Ko = bleuKo || rougeKo;
        DoubleKo = bleuKo && rougeKo;
        TempsEcoule = !SortieDuRing && !Ko && gestionnaire.SecondesRestantes <= 0;
        VictoireParfaite = !SortieDuRing &&
            ((bleuKo && PleineVie(rouge)) || (rougeKo && PleineVie(bleu)));
    }

    private static bool EstSortiDuRing(FighterHealth combattant) => combattant != null &&
        combattant.TryGetComponent(out FighterRingOut sortie) && sortie.EstSortiDuRing;

    private static bool PleineVie(FighterHealth combattant) => combattant != null && combattant.EstVivant &&
        combattant.PointsVie == combattant.PointsVieMaximum;
}
