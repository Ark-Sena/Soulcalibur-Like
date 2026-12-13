using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FlammesSelection : MonoBehaviour
{
    // Atlas de 30 images (6 × 5), lues de gauche à droite et de haut en bas.
    private const int Colonnes = 6;
    private const int Lignes = 5;

    [SerializeField] private RawImage gauche;
    [SerializeField] private RawImage droite;
    [SerializeField, Min(1f)] private float imagesParSeconde = 25f; // Cadence d'animation de l'atlas des flammes.

    private int derniereImage = -1;

    private void Update()
    {
        if (gauche == null || droite == null || gauche.texture == null) return;

        int image = (int)(Time.unscaledTimeAsDouble * imagesParSeconde % (Colonnes * Lignes));
        if (image == derniereImage) return;
        derniereImage = image;

        // Un demi-texel de marge évite de filtrer la case voisine aux bords de la flamme.
        Vector2 pas = gauche.texture.texelSize;
        float u = (float)(image % Colonnes) / Colonnes + pas.x * 0.5f;
        float v = 1f - (float)(image / Colonnes + 1) / Lignes + pas.y * 0.5f;
        Rect caseAtlas = new Rect(u, v, 1f / Colonnes - pas.x, 1f / Lignes - pas.y);
        gauche.uvRect = caseAtlas;
        droite.uvRect = caseAtlas;
    }
}
