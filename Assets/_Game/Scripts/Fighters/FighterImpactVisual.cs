using System.Collections;
using UnityEngine;

public class FighterImpactVisual : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly Color CouleurFlash = new Color(2f, 2f, 2f, 1f);

    [SerializeField] private Renderer corps;
    [SerializeField, Min(0f)] private float dureeFlash = 0.1f;

    private FighterImpactResolver impacts;
    private MaterialPropertyBlock proprietes;
    private Coroutine flashCorps;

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

    public void AfficherDegats()
    {
        if (!isActiveAndEnabled || corps == null) return;
        if (flashCorps != null) StopCoroutine(flashCorps);
        flashCorps = StartCoroutine(FaireClignoterCorps());
    }

    private IEnumerator FaireClignoterCorps()
    {
        proprietes.Clear();
        proprietes.SetColor(BaseColor, CouleurFlash);
        corps.SetPropertyBlock(proprietes);
        // L'échéance part de l'impact et suit le temps du jeu, y compris pendant la pause.
        float fin = Time.time + dureeFlash;
        yield return new WaitUntil(() => Time.time >= fin);
        if (corps != null) corps.SetPropertyBlock(null);
        flashCorps = null;
    }

    private void OnDisable()
    {
        if (impacts != null)
            impacts.DegatsRecus -= AfficherDegats;

        StopAllCoroutines();
        flashCorps = null;
        if (corps != null) corps.SetPropertyBlock(null);
    }
}
