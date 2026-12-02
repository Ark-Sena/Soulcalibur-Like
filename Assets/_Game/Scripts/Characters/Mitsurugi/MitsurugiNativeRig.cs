using System.Collections;
using UnityEngine;

// Relie le combat à l'Animator. Le SkinnedMeshRenderer déforme le modèle avec les os des clips.
[DefaultExecutionOrder(10)]
[DisallowMultipleComponent]
public sealed class MitsurugiNativeRig : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SkinnedMeshRenderer surface;

    public const float NativeStep = 1f / 50f;

    private static readonly WaitForFixedUpdate ApresAnimation = new();

    private FighterCombat combat;
    private FighterGuard garde;
    private FighterReaction reaction;
    private FighterMovement mouvement;
    private uint derniereAttaque;
    private uint dernierImpact;
    private Transform[] os;
    private Pose[] precedente;
    private Pose[] courante;
    private bool poseDisponible;
    private bool poseAffichee;

    private void OnEnable()
    {
        combat = GetComponentInParent<FighterCombat>();
        garde = GetComponentInParent<FighterGuard>();
        reaction = GetComponentInParent<FighterReaction>();
        mouvement = GetComponentInParent<FighterMovement>();
        os = surface.bones;
        precedente = new Pose[os.Length];
        courante = new Pose[os.Length];
        poseDisponible = false;
        StartCoroutine(LirePosesAnimator());
    }

    private void FixedUpdate()
    {
        RestaurerPoseAnimator();

        Vector2 vitesse = mouvement != null && mouvement.isActiveAndEnabled ? mouvement.VitesseAnimation : Vector2.zero;
        vitesse = vitesse.sqrMagnitude < .0025f ? Vector2.zero : Vector2.ClampMagnitude(vitesse, 1f);
        animator.SetFloat("Lateral", vitesse.x, .1f, NativeStep);
        animator.SetFloat("Avance", vitesse.y, .1f, NativeStep);
        animator.SetInteger("Pas", mouvement != null ? (int)mouvement.PasActuel : 0);
        PostureGarde posture = garde != null ? garde.Posture : PostureGarde.Aucune;
        animator.SetBool("Garde", posture != PostureGarde.Aucune);
        animator.SetBool("GardeBasse", posture == PostureGarde.Basse);
        ActualiserAttaque();
        ActualiserReaction();
    }

    private void ActualiserAttaque()
    {
        bool attaque = combat != null && combat.AttaqueEnCours;
        animator.SetBool("Attaque", attaque);
        if (!attaque)
        {
            animator.ResetTrigger("NouvelleAttaque");
            return;
        }
        if (combat.NumeroAttaque == derniereAttaque) return;
        derniereAttaque = combat.NumeroAttaque;
        animator.SetFloat("VitesseAttaque", 1f / Mathf.Max(NativeStep, combat.DureeAttaque));
        animator.SetInteger("TypeAttaque", combat.DeuxiemeHorizontale ? 3 : (int)combat.AttaqueActuelle);
        animator.SetTrigger("NouvelleAttaque");
    }

    private void ActualiserReaction()
    {
        bool impact = reaction != null && (reaction.HitstunActif || reaction.BlockstunActif);
        animator.SetBool("Reaction", impact);
        if (!impact)
        {
            animator.ResetTrigger("NouvelImpact");
            return;
        }
        if (reaction.NumeroImpact == dernierImpact) return;
        dernierImpact = reaction.NumeroImpact;
        bool moyen = reaction.HauteurImpact == AttackHeight.Mid;
        animator.SetInteger("TypeImpact", (int)reaction.ActionImpact);
        animator.SetBool("ImpactBloque", reaction.BlockstunActif);
        animator.SetBool("ImpactMoyen", moyen);
        animator.SetBool("MoyenRecuAccroupi", moyen && reaction.AccroupiALImpact);
        animator.SetTrigger("NouvelImpact");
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
        float t = Mathf.Clamp01((float)((Time.timeAsDouble - Time.fixedTimeAsDouble) / Time.fixedDeltaTime));
        for (int i = 0; i < os.Length; i++)
            os[i].SetLocalPositionAndRotation(Vector3.Lerp(precedente[i].position, courante[i].position, t),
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
        StopAllCoroutines();
        RestaurerPoseAnimator();
    }
}
