using UnityEngine;

public sealed class AnimationVillageDuVent : AnimationArene
{
    [SerializeField] private Defilement[] textures;
    [SerializeField] private Trajet[] trajets;

    protected override void Animer(float temps)
    {
        Defiler(textures, temps);
        Deplacer(trajets, temps);
    }
}
