using System.Collections;
using UnityEngine;

// Relie le combat à l'Animator. Le SkinnedMeshRenderer déforme le modèle avec les os des clips.
[DefaultExecutionOrder(10)]
[DisallowMultipleComponent]
public sealed class MitsurugiNativeRig : MonoBehaviour
{
    private const float PasNatif = 1f / 50f;
    private const float SeuilVitesseCarree = 0.0025f;
    private const float AmortissementVitesse = 0.1f;

    private static readonly WaitForFixedUpdate ApresAnimation = new();

    private static readonly int ParamLateral = Animator.StringToHash("Lateral");
    private static readonly int ParamAvance = Animator.StringToHash("Avance");
    private static readonly int ParamPas = Animator.StringToHash("Pas");
    private static readonly int ParamProjection = Animator.StringToHash("Projection");
    private static readonly int ParamSol = Animator.StringToHash("Sol");
    private static readonly int ParamSortieRing = Animator.StringToHash("SortieRing");
    private static readonly int ParamPostureArme = Animator.StringToHash("PostureArme");
    private static readonly int ParamGarde = Animator.StringToHash("Garde");
    private static readonly int ParamGardeBasse = Animator.StringToHash("GardeBasse");
    private static readonly int ParamAccroupi = Animator.StringToHash("Accroupi");
    private static readonly int ParamAttaque = Animator.StringToHash("Attaque");
    private static readonly int ParamNouvelleAttaque = Animator.StringToHash("NouvelleAttaque");
    private static readonly int ParamVitesseAttaque = Animator.StringToHash("VitesseAttaque");
    private static readonly int ParamTypeAttaque = Animator.StringToHash("TypeAttaque");
    private static readonly int ParamReaction = Animator.StringToHash("Reaction");
    private static readonly int ParamTypeImpact = Animator.StringToHash("TypeImpact");
    private static readonly int ParamNouvelImpact = Animator.StringToHash("NouvelImpact");
    private static readonly int ParamImpactBloque = Animator.StringToHash("ImpactBloque");
    private static readonly int ParamImpactMoyen = Animator.StringToHash("ImpactMoyen");
    private static readonly int ParamMoyenRecuAccroupi = Animator.StringToHash("MoyenRecuAccroupi");
    private static readonly int ParamCibleAccroupie = Animator.StringToHash("CibleAccroupie");
    private static readonly int ParamCibleEnChute = Animator.StringToHash("CibleEnChute");
    private static readonly int ParamVarianteRebond = Animator.StringToHash("VarianteRebond");

    [SerializeField] private Animator animator;
    [SerializeField] private SkinnedMeshRenderer surface;
    [SerializeField] private Transform piedDroit;
    [SerializeField] private Transform piedGauche;
    [SerializeField] private LayerMask solDesAppuis = 1;

    public Transform PiedDroit => piedDroit;
    public Transform PiedGauche => piedGauche;

    private FighterCombat combat;
    private FighterProjection projection;
    private FighterGroundRecovery sol;
    private FighterGuard garde;
    private FighterReaction reaction;
    private FighterMovement mouvement;
    private FighterMotor moteur;
    private uint derniereAttaque;
    private uint dernierImpact;
    private Transform[] os;
    private Pose[] precedente;
    private Pose[] courante;
    private bool poseDisponible;
    private bool poseAffichee;
    private Pose ancrageLocal;
    private bool ancrageProjection;

    private void Awake()
    {
        ancrageLocal = new Pose(transform.localPosition, transform.localRotation);
    }

    private void OnEnable()
    {
        combat = GetComponentInParent<FighterCombat>();
        projection = GetComponentInParent<FighterProjection>();
        sol = GetComponentInParent<FighterGroundRecovery>();
        garde = GetComponentInParent<FighterGuard>();
        reaction = GetComponentInParent<FighterReaction>();
        mouvement = GetComponentInParent<FighterMovement>();
        moteur = GetComponentInParent<FighterMotor>();
        if (moteur != null) moteur.Repositionne += ReinitialiserSortieRing;
        if (surface == null || animator == null)
        {
            enabled = false;
            return;
        }
        os = surface.bones;
        precedente = new Pose[os.Length];
        courante = new Pose[os.Length];
        poseDisponible = false;
        StartCoroutine(LirePosesAnimator());
    }

    private void FixedUpdate()
    {
        RestaurerAncrage();
        RestaurerPoseAnimator();
        AlignerSurLesAppuis();

        Vector2 vitesse = mouvement != null && mouvement.isActiveAndEnabled ? mouvement.VitesseAnimation : Vector2.zero;
        if (vitesse.sqrMagnitude < SeuilVitesseCarree) vitesse = Vector2.zero;
        animator.SetFloat(ParamLateral, vitesse.x, AmortissementVitesse, PasNatif);
        animator.SetFloat(ParamAvance, vitesse.y, AmortissementVitesse, PasNatif);
        animator.SetInteger(ParamPas, mouvement != null ? (int)mouvement.PasActuel : 0);
        animator.SetInteger(ParamProjection, projection != null ? (int)projection.EtatAnimator : 0);
        animator.SetInteger(ParamSol, sol != null ? sol.EtatAnimator : 0);
        animator.SetBool(ParamSortieRing, moteur != null && moteur.BasculeHorsRing);
        animator.SetInteger(ParamPostureArme, combat != null ? (int)combat.Posture : 0);

        PostureGarde posture = garde != null ? garde.Posture : PostureGarde.Aucune;
        animator.SetBool(ParamGarde, posture != PostureGarde.Aucune);
        animator.SetBool(ParamGardeBasse, posture == PostureGarde.Basse);
        animator.SetBool(ParamAccroupi, garde != null && garde.AccroupiSansGarde);

        ActualiserAttaque();
        ActualiserReaction();
    }

    private void ReinitialiserSortieRing()
    {
        if (!poseDisponible || !animator.GetBool(ParamSortieRing)) return;

        // La remise en place peut tomber entre deux ticks. Afficher la pose neutre dès cette image.
        RestaurerPoseAnimator();
        poseDisponible = false;
        animator.SetBool(ParamSortieRing, false);
        animator.Update(0f);
        AlignerSurLesAppuis();
    }

    // La capsule peut chevaucher deux dalles. Le corps prend appui sur la plus basse sous les pieds.
    private void AlignerSurLesAppuis()
    {
        if (mouvement == null || transform.parent == null || piedDroit == null || piedGauche == null) return;
        Vector3 position = transform.parent.TransformPoint(ancrageLocal.position);
        bool poseImposee = (projection != null && projection.EnCours) ||
            (reaction != null && reaction.EnChute) || (sol != null && sol.Actif);
        if (!poseImposee &&
            SolSousPied(piedDroit, position.y, out RaycastHit droit) &&
            SolSousPied(piedGauche, position.y, out RaycastHit gauche))
            position.y = Mathf.Min(droit.point.y, gauche.point.y);
        transform.position = position;
    }

    private bool SolSousPied(Transform pied, float hauteur, out RaycastHit solTouche)
    {
        Vector3 origine = pied.position;
        origine.y = hauteur + 0.15f;
        return Physics.Raycast(origine, Vector3.down, out solTouche, 0.3f, solDesAppuis, QueryTriggerInteraction.Ignore);
    }

    private void ActualiserAttaque()
    {
        bool attaque = combat != null && combat.AttaqueEnCours;
        animator.SetBool(ParamAttaque, attaque);
        if (!attaque)
        {
            animator.ResetTrigger(ParamNouvelleAttaque);
            return;
        }
        if (combat.NumeroAttaque == derniereAttaque) return;

        derniereAttaque = combat.NumeroAttaque;
        animator.SetFloat(ParamVitesseAttaque, 1f / Mathf.Max(PasNatif, combat.DureeAttaque));
        CombatAction typeAttaque = combat.DeuxiemeHorizontale ? CombatAction.HorizontaleSuite : combat.AttaqueActuelle;
        animator.SetInteger(ParamTypeAttaque, (int)typeAttaque);
        animator.SetTrigger(ParamNouvelleAttaque);
    }

    private void ActualiserReaction()
    {
        bool impact = reaction != null && (reaction.EnChute || reaction.HitstunActif || reaction.BlockstunActif);
        animator.SetBool(ParamReaction, impact);
        if (!impact)
        {
            // Une projection suivante doit pouvoir jouer sa propre réception au sol.
            if (sol == null || !sol.Actif) animator.SetInteger(ParamTypeImpact, -1);
            animator.ResetTrigger(ParamNouvelImpact);
            return;
        }
        if (reaction.NumeroImpact == dernierImpact) return;

        dernierImpact = reaction.NumeroImpact;
        bool moyen = reaction.HauteurImpact == AttackHeight.Mid;
        animator.SetInteger(ParamTypeImpact, (int)reaction.ActionImpact);
        animator.SetBool(ParamImpactBloque, reaction.BlockstunActif);
        animator.SetBool(ParamImpactMoyen, moyen);
        animator.SetBool(ParamMoyenRecuAccroupi, moyen && reaction.AccroupiALImpact);
        animator.SetBool(ParamCibleAccroupie, reaction.AccroupiALImpact);
        animator.SetBool(ParamCibleEnChute, reaction.EnChuteALImpact);
        animator.SetInteger(ParamVarianteRebond, reaction.VarianteRebond);
        animator.SetTrigger(ParamNouvelImpact);
    }

    // L'Animator évalue les clips à 50 Hz. Mémoriser ses deux dernières poses suffit au lissage visuel.
    private IEnumerator LirePosesAnimator()
    {
        while (true)
        {
            yield return ApresAnimation;
            (precedente, courante) = (courante, precedente);
            for (int i = 0; i < os.Length; i++)
                os[i].GetLocalPositionAndRotation(out courante[i].position, out courante[i].rotation);
            if (!poseDisponible) System.Array.Copy(courante, precedente, os.Length);
            poseDisponible = true;
        }
    }

    private void LateUpdate()
    {
        if (!poseDisponible) return;
        if (projection != null && projection.LireAncrageAffiche(out Pose ancrage))
        {
            Pose modele = ancrageLocal.GetTransformedBy(ancrage);
            transform.SetPositionAndRotation(modele.position, modele.rotation);
            ancrageProjection = true;
        }
        else RestaurerAncrage();

        float t = Mathf.Clamp01((float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime));
        for (int i = 0; i < os.Length; i++)
            os[i].SetLocalPositionAndRotation(
                Vector3.Lerp(precedente[i].position, courante[i].position, t),
                Quaternion.Slerp(precedente[i].rotation, courante[i].rotation, t));
        poseAffichee = true;
    }

    // Les canaux constants des clips doivent repartir de la vraie pose au prochain pas fixe.
    private void RestaurerPoseAnimator()
    {
        if (!poseAffichee) return;
        for (int i = 0; i < os.Length; i++)
            os[i].SetLocalPositionAndRotation(courante[i].position, courante[i].rotation);
        poseAffichee = false;
    }

    private void OnDisable()
    {
        if (moteur != null) moteur.Repositionne -= ReinitialiserSortieRing;
        StopAllCoroutines();
        RestaurerAncrage();
        RestaurerPoseAnimator();
        transform.localPosition = ancrageLocal.position;
    }

    private void RestaurerAncrage()
    {
        if (!ancrageProjection) return;
        transform.SetLocalPositionAndRotation(ancrageLocal.position, ancrageLocal.rotation);
        ancrageProjection = false;
    }
}
