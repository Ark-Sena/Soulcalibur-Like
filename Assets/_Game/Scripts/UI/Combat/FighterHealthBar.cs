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
        sante.VieModifiee += ActualiserBarre;
        ActualiserBarre();
    }

    private void OnDisable()
    {
        if (sante != null) sante.VieModifiee -= ActualiserBarre;
    }

    private void ActualiserBarre()
    {
        float proportion = (float)sante.PointsVie / sante.PointsVieMaximum;
        barreVie.SetValueWithoutNotify(Mathf.Lerp(barreVie.minValue, barreVie.maxValue, proportion));
    }
}
