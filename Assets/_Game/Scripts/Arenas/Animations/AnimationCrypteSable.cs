using UnityEngine;

public sealed class AnimationCrypteSable : AnimationArene
{
    [SerializeField] private Atlas[] atlas;
    [SerializeField] private Pulsation[] halos;

    protected override void Animer(float temps)
    {
        LireAtlas(atlas, temps);
        Pulser(halos, temps);
    }
}
