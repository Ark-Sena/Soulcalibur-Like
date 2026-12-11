using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class FighterHealthBar : MonoBehaviour
{
    [SerializeField] private FighterHealth sante;
    [Header("Jauge de dégâts récents SCII")]
    [SerializeField] private RectTransform remplissageDegats;
    [SerializeField, Min(0f)] private float delaiAvantDescente = 0.35f;
    [SerializeField, Min(1f)] private float vitesseDescente = 150f;

    private Slider barreVie;
    private FighterReaction reaction;
    private FighterProjection projection;
    private float vieDegats;
    private float chronoAttente;

    private void OnEnable()
    {
        barreVie = GetComponent<Slider>();
        if (sante == null) return;

        reaction = sante.GetComponent<FighterReaction>();
        projection = sante.GetComponent<FighterProjection>();
        barreVie.minValue = 0f;
        vieDegats = sante.PointsVie;
        sante.VieModifiee += ActualiserBarre;
        ActualiserBarre();
    }

    private void OnDisable()
    {
        if (sante != null) sante.VieModifiee -= ActualiserBarre;
    }

    private void Update()
    {
        if (remplissageDegats == null || sante == null || Time.timeScale <= 0f) return;

        float cible = sante.PointsVie;
        if (vieDegats <= cible)
        {
            vieDegats = cible;
            AppliquerJaugeDegats();
            return;
        }

        bool enCombo = (reaction != null && (reaction.HitstunActif || reaction.EnChute)) ||
            (projection != null && projection.Subie);
        if (enCombo)
        {
            chronoAttente = delaiAvantDescente;
            AppliquerJaugeDegats();
            return;
        }

        if (chronoAttente > 0f)
        {
            chronoAttente -= Time.deltaTime;
            AppliquerJaugeDegats();
            return;
        }

        vieDegats = Mathf.MoveTowards(vieDegats, cible, vitesseDescente * Time.deltaTime);
        AppliquerJaugeDegats();
    }

    private void ActualiserBarre()
    {
        if (barreVie.maxValue != sante.PointsVieMaximum)
        {
            // Un nouveau maximum peut borner la valeur et déclencher onValueChanged.
            barreVie.SetValueWithoutNotify(0f);
            barreVie.maxValue = sante.PointsVieMaximum;
        }

        float vieActuelle = sante.PointsVie;
        barreVie.SetValueWithoutNotify(vieActuelle);

        if (vieActuelle >= vieDegats)
        {
            vieDegats = vieActuelle;
            chronoAttente = 0f;
        }
        else
        {
            chronoAttente = delaiAvantDescente;
        }

        AppliquerJaugeDegats();
    }

    private void AppliquerJaugeDegats()
    {
        if (remplissageDegats == null || sante == null) return;
        float ratio = sante.PointsVieMaximum > 0 ? Mathf.Clamp01(vieDegats / sante.PointsVieMaximum) : 0f;

        if (barreVie.direction == Slider.Direction.RightToLeft)
        {
            remplissageDegats.anchorMin = new Vector2(1f - ratio, 0f);
            remplissageDegats.anchorMax = Vector2.one;
        }
        else
        {
            remplissageDegats.anchorMin = Vector2.zero;
            remplissageDegats.anchorMax = new Vector2(ratio, 1f);
        }
    }
}
