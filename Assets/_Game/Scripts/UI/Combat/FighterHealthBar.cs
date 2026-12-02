using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class FighterHealthBar : MonoBehaviour
{
    [SerializeField] private FighterHealth sante;
    private Slider barreVie;

    private void OnEnable()
    {
        barreVie = GetComponent<Slider>();
        if (sante == null) return;
        barreVie.minValue = 0f;
        sante.VieModifiee += ActualiserBarre;
        ActualiserBarre();
    }

    private void OnDisable()
    {
        if (sante != null) sante.VieModifiee -= ActualiserBarre;
    }

    private void ActualiserBarre()
    {
        if (barreVie.maxValue != sante.PointsVieMaximum)
        {
            // Un nouveau maximum peut borner la valeur et déclencher onValueChanged.
            barreVie.SetValueWithoutNotify(0f);
            barreVie.maxValue = sante.PointsVieMaximum;
        }
        barreVie.SetValueWithoutNotify(sante.PointsVie);
    }
}
