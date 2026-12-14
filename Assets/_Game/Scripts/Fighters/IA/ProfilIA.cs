using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Profil IA")]
public sealed class ProfilIA : ScriptableObject
{
    [SerializeField] private string nomProfil = "Normal";

    [Header("Rythme en secondes")]
    [SerializeField, Min(0.02f)] private float delaiReaction = 0.12f;
    [SerializeField, Min(0.02f)] private float intervalleDecisionMin = 0.28f;
    [SerializeField, Min(0.02f)] private float intervalleDecisionMax = 0.46f;

    [Header("Probabilités")]
    [SerializeField, Range(0f, 1f)] private float chanceGarde = 0.57f;
    [Tooltip("Probabilité de reconnaître un coup bas lorsqu'une garde a été décidée.")]
    [SerializeField, Range(0f, 1f)] private float chanceGardeBasse = 0.55f;
    [SerializeField, Range(0f, 1f)] private float agressivite = 0.60f;
    [SerializeField, Range(0f, 1f)] private float chanceEnchainement = 0.50f;
    [SerializeField, Range(0f, 1f)] private float chancePunition = 0.45f;
    [SerializeField, Range(0f, 1f)] private float chancePasLateral = 0.22f;
    [SerializeField, Range(0f, 1f)] private float chanceProjection = 0.16f;
    [SerializeField, Range(0f, 1f)] private float chanceDechoppe = 0.45f;
    [SerializeField, Range(0f, 1f)] private float chanceUkemi = 0.50f;
    [SerializeField, Range(0f, 1f)] private float conscienceBord = 0.55f;

    [Header("Espacement en mètres")]
    [SerializeField, Min(0f)] private float distanceIdealeMin = 0.95f;
    [SerializeField, Min(0f)] private float distanceIdealeMax = 1.50f;

    public string NomProfil => nomProfil;
    public float DelaiReaction => delaiReaction;
    public float IntervalleDecisionMin => intervalleDecisionMin;
    public float IntervalleDecisionMax => intervalleDecisionMax;
    public float ChanceGarde => chanceGarde;
    public float ChanceGardeBasse => chanceGardeBasse;
    public float Agressivite => agressivite;
    public float ChanceEnchainement => chanceEnchainement;
    public float ChancePunition => chancePunition;
    public float ChancePasLateral => chancePasLateral;
    public float ChanceProjection => chanceProjection;
    public float ChanceDechoppe => chanceDechoppe;
    public float ChanceUkemi => chanceUkemi;
    public float ConscienceBord => conscienceBord;
    public float DistanceIdealeMin => distanceIdealeMin;
    public float DistanceIdealeMax => distanceIdealeMax;

    private void OnValidate()
    {
        intervalleDecisionMax = Mathf.Max(intervalleDecisionMin, intervalleDecisionMax);
        distanceIdealeMax = Mathf.Max(distanceIdealeMin, distanceIdealeMax);
    }
}
