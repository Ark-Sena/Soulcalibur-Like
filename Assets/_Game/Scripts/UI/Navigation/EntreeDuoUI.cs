using System.Collections;
using UnityEngine;

internal static class EntreeDuoUI
{
    // Anime les cadres dans le Canvas sans modifier les caméras ni les poses des modèles.
    public static IEnumerator Glisser(RectTransform gauche, RectTransform droite, float delai, float duree)
    {
        Canvas toile = gauche.GetComponentInParent<Canvas>().rootCanvas;
        Vector2 departGauche = gauche.anchoredPosition;
        Vector2 departDroite = droite.anchoredPosition;
        double debut = Time.unscaledTimeAsDouble + delai;
        float progression = 0f;
        while (progression < 1f)
        {
            progression = Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - debut) / duree);
            float distance = toile.pixelRect.width * 0.5f / toile.scaleFactor;
            Vector2 decalage = Vector2.right * (distance * (1f - Mathf.SmoothStep(0f, 1f, progression)));
            gauche.anchoredPosition = departGauche - decalage;
            droite.anchoredPosition = departDroite + decalage;
            yield return null;
        }
    }
}
