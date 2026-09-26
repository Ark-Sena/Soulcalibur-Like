using UnityEngine;

public class FighterRecoveryVisual : MonoBehaviour
{
    [SerializeField] private FighterCombat combat;
    [SerializeField] private LineRenderer fond;
    [SerializeField] private LineRenderer progression;
    [SerializeField, Min(0.01f)] private float rayon = 0.18f;
    private const int Segments = 48;
    private Camera cameraVue;

    private void Awake() => cameraVue = Camera.main;

    private void LateUpdate()
    {
        bool visible = combat != null && combat.AttaqueEnCours;
        fond.enabled = progression.enabled = visible;
        if (!visible) return;

        if (cameraVue != null) transform.rotation = cameraVue.transform.rotation;
        DessinerCercle(fond, 1f);
        DessinerCercle(progression, combat.ProgressionRecuperation);
    }

    private void OnDisable()
    {
        if (fond != null) fond.enabled = false;
        if (progression != null) progression.enabled = false;
    }

    private void DessinerCercle(LineRenderer ligne, float proportion)
    {
        ligne.positionCount = Segments + 1;
        for (int i = 0; i <= Segments; i++)
        {
            float angle = proportion * i / Segments * Mathf.PI * 2f;
            ligne.SetPosition(i, new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f) * rayon);
        }
    }
}
