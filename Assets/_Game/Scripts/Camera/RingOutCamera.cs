using UnityEngine;

// Un plan par sortie. BattleCamera l'avance avec le même pas de 20 ms que le suivi normal.
internal sealed class RingOutCamera
{
    private const float RatioPal = 1.1988f;
    private const float InclinaisonSortie = 17.3f / 360f;
    private readonly BattleCameraState.CibleCombattant bleu, rouge;
    private readonly float angleInitial, sens, degagement;
    private readonly CharacterController forme;
    private readonly FighterRingOut victime;
    private float gain, rotation;
    private int ticks;

    public bool SortieBleue { get; }
    public Vector3 AncrageBleu => bleu.Ancrage;
    public Vector3 AncrageRouge => rouge.Ancrage;
    public float Transition => Mathf.SmoothStep(0f, 1f, ticks / 18f);

    public RingOutCamera(BattleCameraState suivi, ProtectionCamera protection, bool sortieBleue, CharacterController forme,
        Vector3 pointBleu, Vector3 pointRouge, float echelle)
    {
        this.forme = forme;
        victime = forme.GetComponent<FighterRingOut>();
        SortieBleue = sortieBleue;
        // Garder le dernier sol du plateau, même si le rayon sous les pieds atteint déjà la rive.
        bleu = new(pointBleu, suivi.SolLisse, echelle, pointBleu, Vector2.zero);
        rouge = new(pointRouge, suivi.SolLisse, echelle, pointRouge, Vector2.zero);
        angleInitial = suivi.AngleTours;
        Vector3 versVictime = sortieBleue ? pointBleu - pointRouge : pointRouge - pointBleu;
        float cote = Vector3.Cross(versVictime, suivi.Position - suivi.Cible).y;
        sens = Mathf.Sign(cote);
        Vector3 milieu = (pointBleu + pointRouge) * 0.5f;
        milieu.y = suivi.Cible.y;
        degagement = protection.DegagementOrbite(milieu, suivi.Position - suivi.Cible, sens);
    }

    public Vector3 Avancer(BattleCameraState suivi)
    {
        suivi.Avancer(bleu, rouge, rotationAutomatique: false);
        // Sur une sortie lente (1B), les pieds peuvent encore glisser sur le rebord.
        bool verdict = victime != null && victime.EstSortiDuRing;
        if (gain > 0f || !forme.isGrounded || verdict)
        {
            // Accélère légèrement l'orbite une fois la sortie confirmée pour couvrir toute l'annonce.
            float pas = verdict ? 1.21f : 1f;
            gain = Mathf.Min(0.765f, gain + 0.000165f * RatioPal * pas);
            rotation = Mathf.Lerp(rotation, 0.123825f * RatioPal, gain * pas);
        }
        ticks++;
        // Contourne un pilier proche dès les premiers ticks avant de rejoindre l'orbite normale.
        float avance = Mathf.Min(degagement, ticks * 2f / 360f);
        float restant = 1f - Mathf.Clamp01(rotation / (47.7f / 360f));
        suivi.AngleTours = angleInitial + sens * (rotation + avance * restant);
        // Incline progressivement la vue vers la plongée de sortie sans modifier le suivi avant le bord.
        return suivi.CalculerPosition(Mathf.Lerp(BattleCameraState.InclinaisonTours, InclinaisonSortie, Transition));
    }
}
