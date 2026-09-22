using System;
using UnityEngine;

public class FighterHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int pointsVieMaximum = 100;
    [SerializeField, Min(0)] private int pointsVie = 100;

    public int PointsVie => pointsVie;
    public int PointsVieMaximum => pointsVieMaximum;
    public bool EstVivant => pointsVie > 0;
    public event Action VieModifiee;

    private void OnValidate()
    {
        pointsVieMaximum = Mathf.Max(1, pointsVieMaximum);
        DefinirPointsVie(pointsVie);
    }

    public void DefinirPointsVie(int valeur)
    {
        pointsVie = Mathf.Clamp(valeur, 0, pointsVieMaximum);
        VieModifiee?.Invoke();
    }

    public void RecevoirDegats(int degats)
    {
        DefinirPointsVie(pointsVie - Mathf.Max(0, degats));
    }

    public void RestaurerVie()
    {
        DefinirPointsVie(pointsVieMaximum);
    }
}
