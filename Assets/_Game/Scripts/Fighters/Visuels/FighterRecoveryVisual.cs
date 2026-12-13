using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas))]
[DefaultExecutionOrder(60)] // Oriente la jauge après le suivi de BattleCamera.
public sealed class FighterRecoveryVisual : MonoBehaviour
{
    [SerializeField] private Image remplissage;
    private FighterCombat combat;
    private Canvas canevas;
    private Camera cameraVue;

    private void Awake()
    {
        combat = GetComponentInParent<FighterCombat>();
        canevas = GetComponent<Canvas>();
        cameraVue = Camera.main;
    }

    private void LateUpdate()
    {
        float progression = combat != null ? combat.ProgressionRecuperation : 1f;
        canevas.enabled = Time.timeScale > 0f && progression < 1f;
        if (!canevas.enabled) return;

        if (remplissage != null) remplissage.fillAmount = progression;
        if (cameraVue != null) transform.rotation = cameraVue.transform.rotation;
    }

    private void OnDisable()
    {
        if (canevas != null) canevas.enabled = false;
    }
}
