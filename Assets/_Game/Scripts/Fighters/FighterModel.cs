using UnityEngine;

// Les vitesses et la courbe de pas accompagnent les animations du personnage.
[DisallowMultipleComponent]
public sealed class FighterModel : MonoBehaviour
{
    [Header("Vitesse des pas (unités/s)")]
    [SerializeField, Min(0f)] private float vitesseAvant = 1.1f;
    [SerializeField, Min(0f)] private float vitesseArriere = 0.7f;
    [SerializeField, Min(0f)] private float vitesseLaterale = 1.8f;

    [Header("Course et pas bref")]
    [SerializeField, Min(0f)] private float vitesseCourseAvant = 7f;
    [SerializeField, Min(0f)] private float vitesseCourseArriere = 2.37f;
    [Tooltip("Distance latérale cumulée en mètres, en fonction du temps en secondes.")]
    [SerializeField] private AnimationCurve trajetPasLateral;

    public float VitesseAvant => vitesseAvant;
    public float VitesseArriere => vitesseArriere;
    public float VitesseLaterale => vitesseLaterale;
    public float VitesseCourseAvant => vitesseCourseAvant;
    public float VitesseCourseArriere => vitesseCourseArriere;
    public AnimationCurve TrajetPasLateral => trajetPasLateral;
}
