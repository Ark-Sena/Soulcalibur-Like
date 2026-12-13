using UnityEngine;

public sealed class AnimationXiwei : AnimationArene
{
    [SerializeField] private Defilement[] textures;

    protected override void Animer(float temps)
    {
        Defiler(textures, temps);
    }
}
