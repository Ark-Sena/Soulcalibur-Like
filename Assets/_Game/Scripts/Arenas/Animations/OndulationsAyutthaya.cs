using UnityEngine;

// Une onde d'eau par combattant. Le plan d'eau reste traversable et n'intervient pas dans la physique.
[DisallowMultipleComponent]
public sealed class OndulationsAyutthaya : MonoBehaviour
{
    [SerializeField] private MeshCollider rive;
    [SerializeField] private Mesh carre;
    [SerializeField] private Material ondulation;
    [SerializeField, Min(0f)] private float coteInitial = 1.2f;
    [SerializeField, Min(0f)] private float croissanceParTick = 0.11988f;
    [SerializeField, Range(0f, 1f)] private float opaciteInitiale = 0.9f;
    [SerializeField, Min(0f)] private float perteParTick = 0.011988f;
    [SerializeField, Min(1)] private int dureeTicks = 83;

    private class Onde
    {
        public CharacterController joueur;
        public FighterRingOut sortie;
        public Vector3 pieds, centre;
        public int age;
        public bool sortieSignalee;
        public readonly MaterialPropertyBlock proprietes = new();
    }

    private const float DecalageSurfaceEau = 0.01f;

    private Onde[] ondes = System.Array.Empty<Onde>();
    private static readonly int Opacite = Shader.PropertyToID("_EffectAlpha");

    private void OnEnable()
    {
        var joueurs = FindObjectsByType<CharacterController>();
        ondes = new Onde[joueurs.Length];
        for (int i = 0; i < joueurs.Length; i++)
        {
            ondes[i] = new Onde
            {
                joueur = joueurs[i],
                sortie = joueurs[i].GetComponent<FighterRingOut>(),
                pieds = Pieds(joueurs[i])
            };
        }
    }

    private static Vector3 Pieds(CharacterController joueur) =>
        joueur.bounds.center - Vector3.up * joueur.bounds.extents.y;

    private void FixedUpdate()
    {
        if (rive == null || ondes == null) return;
        int calqueRive = 1 << rive.gameObject.layer;
        foreach (Onde onde in ondes)
        {
            if (onde.joueur == null || onde.sortie == null) continue;
            bool sorti = onde.sortie.EstSortiDuRing;
            Vector3 pieds = Pieds(onde.joueur);
            Vector3 trajet = pieds - onde.pieds;
            if (onde.sortieSignalee && !sorti)
                onde.age = 0;
            else if (onde.age > 0)
                onde.age = onde.age < dureeTicks ? onde.age + 1 : 0;
            else if (trajet.y < 0f && (sorti || (onde.joueur.excludeLayers.value & calqueRive) != 0)
                && rive.Raycast(new Ray(onde.pieds, trajet), out RaycastHit contact, trajet.magnitude))
            {
                onde.centre = contact.point + Vector3.up * DecalageSurfaceEau;
                onde.age = 1;
            }
            onde.pieds = pieds;
            onde.sortieSignalee = sorti;
        }
    }

    private void LateUpdate()
    {
        if (ondulation == null || carre == null || ondes == null) return;
        foreach (Onde onde in ondes)
        {
            if (onde.age == 0) continue;
            float alpha = opaciteInitiale - (onde.age - 1) * perteParTick;
            if (alpha <= 0f) continue;
            onde.proprietes.SetFloat(Opacite, alpha);
            float cote = coteInitial + onde.age * croissanceParTick;
            var matrice = Matrix4x4.TRS(onde.centre, Quaternion.Euler(90f, 0f, 0f), Vector3.one * cote);
            var rendu = new RenderParams(ondulation) { matProps = onde.proprietes };
            Graphics.RenderMesh(rendu, carre, 0, matrice);
        }
    }
}
