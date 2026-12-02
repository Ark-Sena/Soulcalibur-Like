using UnityEngine;

// Noyau du suivi normal PAL. Provenance et limites : Docs/CameraCombat.md.
public sealed class BattleCameraState
{
    public readonly struct CibleCombattant
    {
        public readonly Vector3 Ancrage;
        public readonly float Sol;
        public readonly float Echelle;
        public readonly Vector3 OrigineAnimee;
        public readonly Vector2 IntervalleVertical;

        public CibleCombattant(Vector3 ancrage, float sol, float echelle,
            Vector3 origineAnimee, Vector2 intervalleVertical)
        {
            Ancrage = ancrage;
            Sol = sol;
            Echelle = echelle;
            OrigineAnimee = origineAnimee;
            IntervalleVertical = intervalleVertical;
        }
    }

    private const float QPal = 1.198799967765808f;
    public const float InclinaisonTours = 0.0076500000432133675f;

    public Vector3 Cible;
    public float Distance;
    public float AngleTours;
    public Vector2 GainsHorizontaux;
    public float SolLisse;
    public float HauteurSupplementaire;
    public float BiaisEcartement;
    public float PasRotationMaximal;

    public Vector3 Position
    {
        get
        {
            float angle = AngleTours * Mathf.PI * 2f;
            float inclinaison = InclinaisonTours * Mathf.PI * 2f;
            Vector3 direction = new Vector3(Mathf.Sin(angle) * Mathf.Cos(inclinaison),
                Mathf.Sin(inclinaison), Mathf.Cos(angle) * Mathf.Cos(inclinaison));
            Vector3 position = Cible + Distance * direction;
            position.y = Mathf.Max(0.3f, position.y);
            return position;
        }
    }

    public void Reinitialiser(CibleCombattant bleu, CibleCombattant rouge)
    {
        Vector3 axe = rouge.Ancrage - bleu.Ancrage;
        float ecart = new Vector2(axe.x, axe.z).magnitude;
        Cible = (bleu.Ancrage + rouge.Ancrage) * 0.5f;
        SolLisse = Mathf.Min(bleu.Sol, rouge.Sol);
        HauteurSupplementaire = Mathf.Max(0f, Mathf.Min(bleu.Ancrage.y, rouge.Ancrage.y) - 2f);
        BiaisEcartement = CalculerBiais(ecart);
        Cible.y = CalculerHauteur(ecart);
        Distance = CalculerDistance(ecart, Mathf.Max(bleu.Echelle, rouge.Echelle));
        AngleTours = ecart > 0.0001f ? Mathf.Atan2(axe.x, axe.z) / (2f * Mathf.PI) + 0.25f : 0f;
        GainsHorizontaux = Vector2.one * 0.375f;
        PasRotationMaximal = 1f / 360f;
    }

    public void Avancer(CibleCombattant bleu, CibleCombattant rouge)
    {
        Vector3 milieu = bleu.Ancrage + (rouge.Ancrage - bleu.Ancrage) * 0.5f;
        Vector3 axe = rouge.Ancrage - bleu.Ancrage;
        axe.y = 0f;
        float ecart = axe.magnitude;

        // Conserve le côté de la caméra précédente lorsque les combattants se croisent.
        Vector3 axeAnime = rouge.OrigineAnimee - bleu.OrigineAnimee;
        if (Vector3.Dot(Vector3.Cross(Vector3.up, axeAnime), Position - rouge.OrigineAnimee) < 0f) axe = -axe;
        Cible.x = SuivreAxe(Cible.x, milieu.x, ref GainsHorizontaux.x);
        Cible.z = SuivreAxe(Cible.z, milieu.z, ref GainsHorizontaux.y);

        float butDistance = CalculerDistance(ecart, Mathf.Max(bleu.Echelle, rouge.Echelle));
        float erreur = butDistance - Distance;
        if (Mathf.Abs(erreur) > 0.07f)
        {
            float gain = Mathf.Min(1f, (erreur < 0f ? 0.0625f : 0.17649999260902405f) * QPal);
            // Le code natif borne uniquement le pas positif, pas le rapprochement.
            Distance += Mathf.Min(erreur * gain, 0.2f);
        }
        Distance = Mathf.Clamp(Distance, 3f, 250f);

        SolLisse += 0.125f * QPal * (Mathf.Min(bleu.Sol, rouge.Sol) - SolLisse);
        float hauteurCorps = Mathf.Max(0f, Mathf.Min(bleu.Ancrage.y, rouge.Ancrage.y) - 2f);
        HauteurSupplementaire += 0.25f * QPal * (hauteurCorps - HauteurSupplementaire);
        BiaisEcartement += 0.075f * (CalculerBiais(ecart) - BiaisEcartement);
        Cible.y = CalculerHauteur(ecart);

        bool chevauchement = bleu.IntervalleVertical.x <= rouge.IntervalleVertical.y &&
            rouge.IntervalleVertical.x <= bleu.IntervalleVertical.y;
        if (ecart <= (chevauchement ? 0.4f : 1f)) return;
        float butAngle = Mathf.Atan2(axe.x, axe.z) / (2f * Mathf.PI) + 0.25f;
        float erreurAngle = Mathf.Repeat(butAngle - AngleTours + 0.5f, 1f) - 0.5f;
        float horsZoneMorte = Mathf.Max(0f, Mathf.Abs(erreurAngle) - 0.05f);
        if (PasRotationMaximal < 8f / 360f) PasRotationMaximal += 2f / 360f;
        float pasAngle = Mathf.Min(6f * QPal * horsZoneMorte * horsZoneMorte, PasRotationMaximal);
        AngleTours = Mathf.Repeat(AngleTours + Mathf.Sign(erreurAngle) * pasAngle + 0.5f, 1f) - 0.5f;
    }

    private static float SuivreAxe(float courant, float but, ref float gain)
    {
        float erreur = but - courant;
        gain = Mathf.Abs(erreur) < 0.03f
            ? Mathf.Max(0f, gain - 0.06f * QPal)
            : Mathf.Min(0.375f, gain + 0.02f * QPal);
        return courant + gain * erreur;
    }

    private static float CalculerDistance(float ecart, float echelle)
    {
        float echelleBornee = Mathf.Min(echelle, 1.02f);
        float distance = Mathf.Max(3.2f * echelle, 3.487410068511963f * (0.375f * CorrigerEcartement(ecart)));
        return Mathf.Clamp(distance * echelleBornee, 3.5f * echelleBornee, 10.765000343322754f);
    }

    private float CalculerHauteur(float ecart)
    {
        float eloignement = Mathf.Clamp(ecart - 3f, 0f, 4.5f);
        return Mathf.Max(0.2f, SolLisse + 1f + eloignement * eloignement / 20.25f +
            HauteurSupplementaire + BiaisEcartement);
    }

    private static float CalculerBiais(float ecart)
    {
        return Mathf.Clamp(0.8f * (CorrigerEcartement(ecart) - 4f) / 5f, 0f, 0.8f);
    }

    private static float CorrigerEcartement(float ecart)
    {
        return ecart + (ecart < 7f ? Mathf.Sin((0.25f - (1f / 28f) * ecart) * 2f * Mathf.PI) : 0f);
    }
}
