using UnityEngine;

public sealed class AnimationPalgaea : AnimationArene
{
    [SerializeField] private Defilement[] textures;
    [SerializeField] private Atlas[] atlas;
    [SerializeField] private Pulsation[] halos;
    [SerializeField] private Renderer[] faceCamera;

    protected override void Animer(float temps)
    {
        Defiler(textures, temps);
        LireAtlas(atlas, temps);
        Pulser(halos, temps);
        OrienterVersCamera(faceCamera);
    }
}
