using UnityEngine;

public sealed class AnimationTartaros : AnimationArene
{
    [SerializeField] private Atlas[] atlas;
    [SerializeField] private Trajet[] trajets;

    protected override void Animer(float temps)
    {
        LireAtlas(atlas, temps);
        Deplacer(trajets, temps);
    }
}
