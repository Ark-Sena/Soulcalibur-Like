using UnityEngine;

// Déclenche les effets visuels d'impact, de blocage et de parade sans modifier le combat.
[DisallowMultipleComponent]
[RequireComponent(typeof(FighterImpactResolver), typeof(FighterReaction))]
public sealed class FighterImpactVfx : MonoBehaviour
{
    private const float HauteurImpactHaut = 1.42f;
    private const float HauteurImpactHautAccroupi = 0.95f;
    private const float HauteurImpactMoyen = 1.05f;
    private const float HauteurImpactMoyenAccroupi = 0.78f;
    private const float HauteurImpactBas = 0.38f;
    private const float HauteurImpactAuSol = 0.18f;
    private const float DecalageAvantContact = 0.28f;
    private const int NombreEclatsTouche = 2;
    private const int NombreTraitsBlocage = 12;
    private const int NombreTraitsParade = 16;
    private const int NombreFlashParade = 2;

    [Header("Matériaux VFX additifs")]
    [SerializeField] private Material materiauEclatsT000;
    [SerializeField] private Material materiauFlashT001;
    [SerializeField] private Material materiauTraitsGardeT006;

    [Header("Couleurs d'impact (amplifiées par le shader additif)")]
    [SerializeField] private Color couleurTouche = new Color(1f, 0.88f, 0.65f, 1f);
    // Teinte dorée-blanche du blocage (amplifiée x2 par le shader additif).
    [SerializeField] private Color couleurGarde = new Color(127f / 255f, 123f / 255f, 84f / 255f, 1f);
    [SerializeField] private Color couleurParade = new Color(0.28f, 0.95f, 0.62f, 1f);

    private FighterImpactResolver impacts;
    private FighterReaction reaction;
    private FighterCombat combat;
    private FighterProjection projection;
    private FighterGroundRecovery sol;

    private ParticleSystem systemeEclats;
    private ParticleSystem systemeFlash;
    private ParticleSystem systemeTraitsGarde;

    private uint dernierImpact;
    private EtatProjection dernierEtatProjection;

    private void Awake()
    {
        impacts = GetComponent<FighterImpactResolver>();
        reaction = GetComponent<FighterReaction>();
        combat = GetComponent<FighterCombat>();
        projection = GetComponent<FighterProjection>();
        sol = GetComponent<FighterGroundRecovery>();

        systemeEclats = CreerSystemeAtlas("VfxEclatsTouche", materiauEclatsT000, 4, 4, 0.24f, 0.65f);
        systemeFlash = CreerSystemeAtlas("VfxFlashTouche", materiauFlashT001, 4, 4, 0.18f, 0.85f);
        systemeTraitsGarde = CreerSystemeTraits("VfxTraitsGarde", materiauTraitsGardeT006);
    }

    private void OnEnable()
    {
        if (impacts != null)
        {
            impacts.DegatsRecus += SurTouche;
            impacts.CoupBloque += SurBlocage;
        }

        dernierImpact = reaction != null ? reaction.NumeroImpact : 0;
        dernierEtatProjection = projection != null ? projection.EtatAnimator : EtatProjection.Libre;
    }

    private void OnDisable()
    {
        if (impacts != null)
        {
            impacts.DegatsRecus -= SurTouche;
            impacts.CoupBloque -= SurBlocage;
        }
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f) return;

        if (reaction != null && reaction.NumeroImpact != dernierImpact)
        {
            dernierImpact = reaction.NumeroImpact;
            if (reaction.ActionImpact == CombatAction.FrappeDeviee)
                JouerParade();
        }

        if (projection != null && projection.EtatAnimator != dernierEtatProjection)
        {
            dernierEtatProjection = projection.EtatAnimator;
            if (dernierEtatProjection == EtatProjection.RiposteFalsePurification)
                JouerParade();
        }
    }

    private void SurTouche()
    {
        if (Time.timeScale <= 0f) return;
        Vector3 position = CalculerPointContact();

        if (systemeEclats != null)
        {
            systemeEclats.transform.position = position;
            var main = systemeEclats.main;
            main.startColor = couleurTouche;
            systemeEclats.Emit(NombreEclatsTouche);
        }

        if (systemeFlash != null)
        {
            systemeFlash.transform.position = position;
            var main = systemeFlash.main;
            main.startColor = couleurTouche;
            systemeFlash.Emit(1);
        }
    }

    private void SurBlocage()
    {
        if (Time.timeScale <= 0f) return;
        Vector3 position = CalculerPointContact();

        if (systemeTraitsGarde != null)
        {
            systemeTraitsGarde.transform.position = position;
            var main = systemeTraitsGarde.main;
            main.startColor = couleurGarde;
            systemeTraitsGarde.Emit(NombreTraitsBlocage);
        }

        if (systemeFlash != null)
        {
            systemeFlash.transform.position = position;
            var main = systemeFlash.main;
            main.startColor = couleurGarde;
            systemeFlash.Emit(1);
        }
    }

    private void JouerParade()
    {
        Vector3 position = CalculerPointContact();

        if (systemeTraitsGarde != null)
        {
            systemeTraitsGarde.transform.position = position;
            var main = systemeTraitsGarde.main;
            main.startColor = couleurParade;
            systemeTraitsGarde.Emit(NombreTraitsParade);
        }

        if (systemeFlash != null)
        {
            systemeFlash.transform.position = position;
            var main = systemeFlash.main;
            main.startColor = couleurParade;
            systemeFlash.Emit(NombreFlashParade);
        }
    }

    private Vector3 CalculerPointContact()
    {
        float hauteur = HauteurImpactMoyen;
        if (sol != null && sol.Couche)
        {
            hauteur = HauteurImpactAuSol;
        }
        else if (reaction != null)
        {
            hauteur = reaction.HauteurImpact switch
            {
                AttackHeight.High => reaction.AccroupiALImpact ? HauteurImpactHautAccroupi : HauteurImpactHaut,
                AttackHeight.Low => HauteurImpactBas,
                _ => reaction.AccroupiALImpact ? HauteurImpactMoyenAccroupi : HauteurImpactMoyen
            };
        }

        Vector3 versAttaquant = transform.forward;
        if (combat != null && combat.Adversaire != null)
        {
            Vector3 ecart = combat.Adversaire.transform.position - transform.position;
            ecart.y = 0f;
            if (ecart.sqrMagnitude > 0.001f)
                versAttaquant = ecart.normalized;
        }

        return transform.position + Vector3.up * hauteur + versAttaquant * DecalageAvantContact;
    }

    private ParticleSystem CreerSystemeAtlas(string nom, Material materiau, int colonnes, int lignes, float duree, float taille)
    {
        if (materiau == null) return null;

        GameObject go = new GameObject(nom);
        go.transform.SetParent(transform, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = duree;
        main.startLifetime = duree;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(taille * 0.85f, taille * 1.15f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 16;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.06f;

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = colonnes;
        sheet.numTilesY = lignes;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        sheet.cycleCount = 1;

        var rendu = ps.GetComponent<ParticleSystemRenderer>();
        rendu.renderMode = ParticleSystemRenderMode.Billboard;
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        return ps;
    }

    private ParticleSystem CreerSystemeTraits(string nom, Material materiau)
    {
        if (materiau == null) return null;

        GameObject go = new GameObject(nom);
        go.transform.SetParent(transform, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.25f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 5.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.18f);
        main.gravityModifier = 0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 48;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        var tailleVie = ps.sizeOverLifetime;
        tailleVie.enabled = true;
        tailleVie.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = 2;
        sheet.numTilesY = 1;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 1f);
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);

        var rendu = ps.GetComponent<ParticleSystemRenderer>();
        rendu.renderMode = ParticleSystemRenderMode.Stretch;
        rendu.velocityScale = 0.05f;
        rendu.lengthScale = 2.6f;
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        return ps;
    }
}
