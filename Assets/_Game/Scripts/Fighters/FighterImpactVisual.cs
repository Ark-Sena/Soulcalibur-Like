using System.Collections;
using UnityEngine;

public class FighterImpactVisual : MonoBehaviour
{
    [SerializeField] private Renderer corps;
    [SerializeField] private Renderer bouclier;
    [SerializeField, Min(0f)] private float dureeFlash = 0.1f;
    [SerializeField, Min(1f)] private float intensiteBlocage = 3f;

    private FighterImpactResolver impacts;
    private MaterialPropertyBlock proprietes;
    private Coroutine flashCorps;
    private Coroutine flashBouclier;

    private void Awake()
    {
        impacts = GetComponent<FighterImpactResolver>();
        proprietes = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (impacts == null) return;
        impacts.DegatsRecus += AfficherDegats;
        impacts.CoupBloque += AfficherBlocage;
    }

    public void AfficherDegats()
    {
        if (!isActiveAndEnabled || corps == null) return;
        if (flashCorps != null) StopCoroutine(flashCorps);
        flashCorps = StartCoroutine(AfficherFlash(corps, "_BaseColor", new Color(2f, 2f, 2f, 1f)));
    }

    public void AfficherBlocage()
    {
        if (!isActiveAndEnabled || bouclier == null) return;
        Color couleur = bouclier.sharedMaterial.GetColor("_Color");
        Color couleurIntense = couleur * intensiteBlocage;
        couleurIntense.a = couleur.a;
        if (flashBouclier != null) StopCoroutine(flashBouclier);
        flashBouclier = StartCoroutine(AfficherFlash(bouclier, "_Color", couleurIntense));
    }

    private IEnumerator AfficherFlash(Renderer cible, string propriete, Color couleur)
    {
        proprietes.Clear();
        proprietes.SetColor(propriete, couleur);
        cible.SetPropertyBlock(proprietes);
        // L'échéance part de l'impact et suit le temps du jeu, y compris pendant la pause.
        float fin = Time.time + dureeFlash;
        yield return new WaitUntil(() => Time.time >= fin);
        if (cible != null) cible.SetPropertyBlock(null);
    }

    private void OnDisable()
    {
        if (impacts != null)
        {
            impacts.DegatsRecus -= AfficherDegats;
            impacts.CoupBloque -= AfficherBlocage;
        }

        StopAllCoroutines();
        flashCorps = null;
        flashBouclier = null;
        if (corps != null) corps.SetPropertyBlock(null);
        if (bouclier != null) bouclier.SetPropertyBlock(null);
    }
}
