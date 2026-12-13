using UnityEngine;

public sealed class AnimationBibliotheque : AnimationArene
{
    [SerializeField] private Defilement[] textures;

    protected override void Animer(float temps)
    {
        Defiler(textures, temps);
    }
}
