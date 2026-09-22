using UnityEngine;
using UnityEngine.UI;

public class FighterHealth : MonoBehaviour
{
    [Header("Points de vie")]
    [SerializeField, Min(1)] private int pointsVieMaximum = 100;
    [SerializeField, Min(0)] private int pointsVie = 100;

    [Header("Interface")]
    [SerializeField] private Slider barreVie;

    public int PointsVie => pointsVie;
    public int PointsVieMaximum => pointsVieMaximum;

    private void OnEnable()
    {
        ActualiserBarre();
    }

    private void OnValidate()
    {
        ActualiserBarre();
    }

    public void DefinirPointsVie(int valeur)
    {
        pointsVie = valeur;
        ActualiserBarre();
    }

    private void ActualiserBarre()
    {
        pointsVieMaximum = Mathf.Max(1, pointsVieMaximum);
        pointsVie = Mathf.Clamp(pointsVie, 0, pointsVieMaximum);

        if (barreVie != null)
            barreVie.SetValueWithoutNotify((float)pointsVie / pointsVieMaximum);
    }
}
