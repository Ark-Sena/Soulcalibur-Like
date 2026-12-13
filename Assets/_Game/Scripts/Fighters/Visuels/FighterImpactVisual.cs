using UnityEngine;

public class FighterImpactVisual : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly Color CouleurFlash = new Color(2f, 2f, 2f, 1f);

    [SerializeField] private Renderer corps;
    [SerializeField, Min(0f)] private float dureeFlash = 0.1f;

    private FighterImpactResolver impacts;
    private MaterialPropertyBlock proprietes;
    private float finFlash = float.NegativeInfinity;
    private bool flashActif;

    private void Awake()
    {
        impacts = GetComponent<FighterImpactResolver>();
        proprietes = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (impacts == null) return;
        impacts.DegatsRecus += AfficherDegats;
    }

    private void AfficherDegats()
    {
        if (!isActiveAndEnabled || corps == null) return;
        proprietes.Clear();
        proprietes.SetColor(BaseColor, CouleurFlash);
        corps.SetPropertyBlock(proprietes);
        // L'échéance part de l'impact et suit le temps du jeu, y compris pendant la pause.
        finFlash = Time.time + dureeFlash;
        flashActif = true;
    }

    private void LateUpdate()
    {
        if (!flashActif || Time.time < finFlash) return;
        flashActif = false;
        if (corps != null) corps.SetPropertyBlock(null);
    }

    private void OnDisable()
    {
        if (impacts != null)
            impacts.DegatsRecus -= AfficherDegats;

        flashActif = false;
        finFlash = float.NegativeInfinity;
        if (corps != null) corps.SetPropertyBlock(null);
    }
}
