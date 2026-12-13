using UnityEngine;

public sealed class AnimationEurydice : AnimationArene
{
    [SerializeField] private Defilement[] textures;
    [SerializeField] private Trajet[] trajets;
    [SerializeField] private Renderer[] faceCamera;

    protected override void Animer(float temps)
    {
        Defiler(textures, temps);
        Deplacer(trajets, temps);
        OrienterVersCamera(faceCamera);
    }
}
