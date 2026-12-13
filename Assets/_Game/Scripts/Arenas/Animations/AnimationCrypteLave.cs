using UnityEngine;

public sealed class AnimationCrypteLave : AnimationArene
{
    [SerializeField] private Defilement[] textures;
    [SerializeField] private Atlas[] atlas;
    [SerializeField] private Pulsation[] halos;

    protected override void Animer(float temps)
    {
        Defiler(textures, temps);
        LireAtlas(atlas, temps);
        Pulser(halos, temps);
    }
}
