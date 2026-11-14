using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterGuard))]
public class FighterPostureVisual : MonoBehaviour
{
    [SerializeField] private Transform visuel;
    [SerializeField, Range(0.1f, 1f)] private float proportionAccroupie = 0.55f;
    [Tooltip("Bas du corps dans le repère local du visuel, pour garder les pieds au sol.")]
    [SerializeField] private float basDuCorps = -1f;

    private FighterGuard garde;
    private Vector3 positionInitiale;
    private Vector3 echelleInitiale;
    private bool initialise;

    private void Awake()
    {
        garde = GetComponent<FighterGuard>();
        if (visuel == null || visuel == transform || !visuel.IsChildOf(transform)) return;
        positionInitiale = visuel.localPosition;
        echelleInitiale = visuel.localScale;
        initialise = true;
    }

    private void LateUpdate()
    {
        if (!initialise || visuel == null) return;
        float proportion = garde.EstAccroupi ? Mathf.Clamp(proportionAccroupie, 0.1f, 1f) : 1f;
        visuel.localScale = new Vector3(echelleInitiale.x, echelleInitiale.y * proportion, echelleInitiale.z);
        visuel.localPosition = positionInitiale + Vector3.up * (basDuCorps * echelleInitiale.y * (1f - proportion));
    }

    private void OnDisable()
    {
        if (!initialise || visuel == null) return;
        visuel.localPosition = positionInitiale;
        visuel.localScale = echelleInitiale;
    }
}
