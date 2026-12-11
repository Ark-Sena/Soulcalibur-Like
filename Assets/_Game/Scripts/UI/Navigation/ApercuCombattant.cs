using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ApercuCombattant : MonoBehaviour
{
    [SerializeField] private Camera cameraApercu;
    [SerializeField] private RawImage image;
    [SerializeField] private Vector2Int resolution = new Vector2Int(640, 768);

    private RenderTexture texture;

    private void OnEnable()
    {
        texture = new RenderTexture(resolution.x, resolution.y, 24, RenderTextureFormat.ARGB32)
        {
            name = $"Apercu_{name}",
            hideFlags = HideFlags.DontSave,
            filterMode = FilterMode.Bilinear
        };
        texture.Create();
        cameraApercu.targetTexture = texture;
        cameraApercu.enabled = true;
        image.texture = texture;
    }

    private void OnDisable()
    {
        if (texture == null) return;
        if (cameraApercu != null)
        {
            cameraApercu.enabled = false;
            cameraApercu.targetTexture = null;
        }
        if (image != null) image.texture = null;
        // Unity libère la cible en fin de frame après le rendu de la caméra.
        Destroy(texture);
        texture = null;
    }
}
