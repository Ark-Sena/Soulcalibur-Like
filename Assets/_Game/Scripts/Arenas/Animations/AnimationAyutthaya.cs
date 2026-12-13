using UnityEngine;

public sealed class AnimationAyutthaya : AnimationArene
{
    [SerializeField] private Atlas[] atlas;

    protected override void Animer(float temps)
    {
        LireAtlas(atlas, temps);
    }
}
