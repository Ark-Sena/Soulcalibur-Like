using UnityEngine;

public sealed class AnimationRuinesEgyptiennes : AnimationArene
{
    [SerializeField] private Defilement[] textures;
    [SerializeField] private Atlas[] atlas;
    [SerializeField] private Pulsation[] halos;
    [SerializeField] private Trajet[] trajets;

    protected override void Animer(float temps)
    {
        Defiler(textures, temps);
        LireAtlas(atlas, temps);
        Pulser(halos, temps);
        Deplacer(trajets, temps);
    }
}
