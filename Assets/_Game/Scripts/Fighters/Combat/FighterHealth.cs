using System;
using UnityEngine;

public class FighterHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int pointsVieMaximum = 240;
    [SerializeField, Min(0)] private int pointsVie = 240;

    public int PointsVie => pointsVie;
    public int PointsVieMaximum => pointsVieMaximum;
    public bool EstVivant => pointsVie > 0;
    public event Action VieModifiee;

#if UNITY_EDITOR
    private void OnValidate()
    {
        pointsVieMaximum = Mathf.Max(1, pointsVieMaximum);
        pointsVie = Mathf.Clamp(pointsVie, 0, pointsVieMaximum);
        if (VieModifiee == null) return;

        // L'interface peut se redessiner une fois que l'Inspector a terminé sa validation.
        UnityEditor.EditorApplication.delayCall -= NotifierSaisieInspector;
        UnityEditor.EditorApplication.delayCall += NotifierSaisieInspector;
    }

    private void NotifierSaisieInspector()
    {
        if (this != null) VieModifiee?.Invoke();
    }
#endif

    private void DefinirPointsVie(int valeur)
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
