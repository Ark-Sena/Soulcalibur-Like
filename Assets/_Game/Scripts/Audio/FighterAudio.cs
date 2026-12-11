using UnityEngine;

// Observateur audio par combattant : réagit aux états exposés sans modifier la simulation 50 Hz.
[DisallowMultipleComponent]
[RequireComponent(typeof(FighterCombat), typeof(FighterImpactResolver), typeof(FighterReaction))]
public sealed class FighterAudio : MonoBehaviour
{
    private const float DelaiMinGarde = 0.25f;
    private const float DelaiMinVoixAttaque = 0.32f;

    [SerializeField] private BanqueAudioCombat banque;

    private FighterCombat combat;
    private FighterCombat combatAdverse;
    private FighterImpactResolver impacts;
    private FighterReaction reaction;
    private FighterGuard garde;
    private FighterProjection projection;
    private FighterGroundRecovery sol;
    private FighterRingOut sortieRing;
    private FighterHealth sante;

    private AudioSource sourceEffets;
    private AudioSource sourceVoix;

    private uint derniereAttaque;
    private uint dernierImpact;
    private PostureArme dernierePosture;
    private EtatProjection dernierEtatProjection;
    private bool derniereGarde;
    private bool dernierSolActif;
    private float prochainSonGarde;
    private float prochaineVoixAttaque;

    private int dernierIndexLame = -1;
    private int dernierIndexChute = -1;
    private int dernierIndexVoixLegere = -1;
    private int dernierIndexVoixLourde = -1;
    private int dernierIndexVoixDegats = -1;

    private void Awake()
    {
        combat = GetComponent<FighterCombat>();
        impacts = GetComponent<FighterImpactResolver>();
        reaction = GetComponent<FighterReaction>();
        garde = GetComponent<FighterGuard>();
        projection = GetComponent<FighterProjection>();
        sol = GetComponent<FighterGroundRecovery>();
        sortieRing = GetComponent<FighterRingOut>();
        sante = GetComponent<FighterHealth>();

        sourceEffets = CreerSource(0.25f);
        sourceVoix = CreerSource(0.25f);
    }

    private AudioSource CreerSource(float spatialisation)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatialisation;
        source.minDistance = 4f;
        source.maxDistance = 24f;
        return source;
    }

    private void OnEnable()
    {
        if (combat != null && combat.Adversaire != null)
            combatAdverse = combat.Adversaire.GetComponent<FighterCombat>();

        if (impacts != null)
        {
            impacts.DegatsRecus += SurDegatsRecus;
            impacts.CoupBloque += SurCoupBloque;
        }
        if (sortieRing != null)
            sortieRing.SortieDuRing += SurSortieDuRing;

        SynchroniserEtatInitial();
    }

    private void OnDisable()
    {
        if (impacts != null)
        {
            impacts.DegatsRecus -= SurDegatsRecus;
            impacts.CoupBloque -= SurCoupBloque;
        }
        if (sortieRing != null)
            sortieRing.SortieDuRing -= SurSortieDuRing;
    }

    private void SynchroniserEtatInitial()
    {
        derniereAttaque = combat != null ? combat.NumeroAttaque : 0;
        dernierImpact = reaction != null ? reaction.NumeroImpact : 0;
        dernierePosture = combat != null ? combat.Posture : PostureArme.Normale;
        dernierEtatProjection = projection != null ? projection.EtatAnimator : EtatProjection.Libre;
        derniereGarde = garde != null && garde.GardeActive;
        dernierSolActif = sol != null && sol.Actif;
    }

    private void LateUpdate()
    {
        if (banque == null || Time.timeScale <= 0f) return;

        ObserverAttaqueEtPosture();
        ObserverGarde();
        ObserverDeviation();
        ObserverProjection();
        ObserverChuteSol();
    }

    private void ObserverAttaqueEtPosture()
    {
        if (combat == null) return;

        if (combat.Posture != dernierePosture)
        {
            PostureArme nouvelle = combat.Posture;
            dernierePosture = nouvelle;
            if (nouvelle == PostureArme.Relic)
                JouerEffet(banque.fourreauRelic, 0.85f);
            else if (nouvelle == PostureArme.Mist)
                JouerVoix(banque.voixPostureMist, 0.75f);
            else if (nouvelle == PostureArme.FullMoonDeath)
                JouerVoix(banque.voixPostureFullMoon, 0.80f);
        }

        if (!combat.AttaqueEnCours || combat.NumeroAttaque == derniereAttaque) return;
        derniereAttaque = combat.NumeroAttaque;

        CombatAction action = combat.DeuxiemeHorizontale ? CombatAction.HorizontaleSuite : combat.AttaqueActuelle;
        FighterAttackProfile.Attaque donnees = combat.LireAttaque(action);

        if (donnees.imparable)
            JouerEffet(banque.imparableFlamme, 0.90f);

        bool estLame = (donnees.zones & (GroupeFrappe.Lame | GroupeFrappe.TraversDeLame)) != 0;
        bool estPied = !estLame && (donnees.zones & (GroupeFrappe.PiedDroit | GroupeFrappe.PiedGauche |
            GroupeFrappe.TibiaDroit | GroupeFrappe.TibiaGauche | GroupeFrappe.GenouDroit | GroupeFrappe.GenouGauche)) != 0;

        if (estLame)
        {
            AudioClip lame = BanqueAudioCombat.ChoisirSansRepetition(banque.balancementsLame, ref dernierIndexLame);
            JouerEffet(lame, 0.80f);
        }
        else if (estPied)
        {
            JouerEffet(banque.coupDePied, 0.85f);
        }

        if (Time.time >= prochaineVoixAttaque)
        {
            bool lourde = donnees.imparable || donnees.faitChuter || donnees.lanceur || donnees.degats >= 20;
            AudioClip cri = lourde
                ? BanqueAudioCombat.ChoisirSansRepetition(banque.voixAttaqueLourde, ref dernierIndexVoixLourde)
                : BanqueAudioCombat.ChoisirSansRepetition(banque.voixAttaqueLegere, ref dernierIndexVoixLegere);
            JouerVoix(cri, lourde ? 0.85f : 0.70f);
            prochaineVoixAttaque = Time.time + DelaiMinVoixAttaque;
        }
    }

    private void ObserverGarde()
    {
        if (garde == null) return;
        bool active = garde.GardeActive;
        if (active && !derniereGarde && Time.time >= prochainSonGarde)
        {
            JouerEffet(banque.maniementGarde, 0.45f);
            prochainSonGarde = Time.time + DelaiMinGarde;
        }
        derniereGarde = active;
    }

    private void ObserverDeviation()
    {
        if (reaction == null || reaction.NumeroImpact == dernierImpact) return;
        dernierImpact = reaction.NumeroImpact;
        if (reaction.ActionImpact == CombatAction.FrappeDeviee)
        {
            JouerEffet(banque.paradeDeviation, 0.95f);
            JouerEffet(banque.rejetDeviation, 0.70f);
        }
    }

    private void ObserverProjection()
    {
        if (projection == null) return;
        EtatProjection etat = projection.EtatAnimator;
        if (etat == dernierEtatProjection) return;
        dernierEtatProjection = etat;

        switch (etat)
        {
            case EtatProjection.ProjectionA:
            case EtatProjection.PriseDividingThrust:
            case EtatProjection.PriseAutumnRequiem:
            case EtatProjection.DivineGift:
            case EtatProjection.GatesOfHell:
            case EtatProjection.EighthBillOfPunishment:
                JouerEffet(banque.saisie, 0.90f);
                JouerVoix(banque.voixProjectionA, 0.95f);
                break;

            case EtatProjection.ProjectionB:
                JouerEffet(banque.saisie, 0.90f);
                JouerVoix(banque.voixProjectionB, 0.95f);
                break;

            case EtatProjection.RiposteFalsePurification:
                JouerEffet(banque.paradeDeviation, 0.95f);
                JouerVoix(banque.voixParade, 0.95f);
                break;

            case EtatProjection.DechoppeA:
            case EtatProjection.DechoppeB:
                JouerEffet(banque.dechoppe, 0.95f);
                break;
        }
    }

    private void ObserverChuteSol()
    {
        if (sol == null) return;
        bool actif = sol.Actif;
        // Un état sol compris entre 1 et 14 correspond à la retombée/attente au sol (au-delà : ukemi).
        if (actif && !dernierSolActif && sol.EtatAnimator > 0 && sol.EtatAnimator <= 14)
        {
            AudioClip chute = BanqueAudioCombat.ChoisirSansRepetition(banque.chutesSol, ref dernierIndexChute);
            JouerEffet(chute, 0.85f);
        }
        dernierSolActif = actif;
    }

    private void SurDegatsRecus()
    {
        if (banque == null || Time.timeScale <= 0f) return;

        AudioClip sonImpact = ChoisirSonImpact();
        JouerEffet(sonImpact, 0.95f);

        if (sante != null && !sante.EstVivant)
            JouerVoix(banque.voixKO, 1f);
        else
            JouerVoix(BanqueAudioCombat.ChoisirSansRepetition(banque.voixDegats, ref dernierIndexVoixDegats), 0.85f);
    }

    private AudioClip ChoisirSonImpact()
    {
        if (combatAdverse == null && combat != null && combat.Adversaire != null)
            combatAdverse = combat.Adversaire.GetComponent<FighterCombat>();

        if (reaction != null)
        {
            CombatAction action = reaction.ActionImpact;
            if (EstCoupMist(action) && banque.impactMist != null)
                return banque.impactMist;

            if (combatAdverse != null)
            {
                FighterAttackProfile.Attaque donnees = combatAdverse.LireAttaque(action);
                bool estLame = (donnees.zones & (GroupeFrappe.Lame | GroupeFrappe.TraversDeLame)) != 0;
                if (!estLame && donnees.zones != GroupeFrappe.Aucun)
                    return banque.impactPied != null ? banque.impactPied : banque.impactVariante;
                if (donnees.degats >= 17 || donnees.faitChuter || donnees.lanceur || donnees.imparable)
                    return banque.impactLameLourd;
                return banque.impactLameLeger;
            }
        }

        return banque.impactLameLeger;
    }

    private void SurCoupBloque()
    {
        if (banque == null || Time.timeScale <= 0f) return;

        bool estPied = false;
        if (combatAdverse == null && combat != null && combat.Adversaire != null)
            combatAdverse = combat.Adversaire.GetComponent<FighterCombat>();

        if (reaction != null && combatAdverse != null)
        {
            FighterAttackProfile.Attaque donnees = combatAdverse.LireAttaque(reaction.ActionImpact);
            bool estLame = (donnees.zones & (GroupeFrappe.Lame | GroupeFrappe.TraversDeLame)) != 0;
            estPied = !estLame && donnees.zones != GroupeFrappe.Aucun;
        }

        AudioClip sonGarde = estPied && banque.gardePied != null ? banque.gardePied : banque.gardeLame;
        JouerEffet(sonGarde, 0.90f);
    }

    private void SurSortieDuRing()
    {
        if (banque == null) return;
        JouerVoix(banque.voixKO, 1f);
    }

    private void JouerEffet(AudioClip clip, float facteur)
    {
        if (clip == null || sourceEffets == null) return;
        sourceEffets.PlayOneShot(clip, banque.volumeCombat * facteur);
    }

    private void JouerVoix(AudioClip clip, float facteur)
    {
        if (clip == null || sourceVoix == null) return;
        sourceVoix.Stop();
        sourceVoix.clip = clip;
        sourceVoix.volume = banque.volumeVoix * facteur;
        sourceVoix.Play();
    }

    private static bool EstCoupMist(CombatAction action) =>
        action is CombatAction.MistThrust or CombatAction.MistPursuit or
        CombatAction.MistStabCombo or CombatAction.MistStabDebut or
        CombatAction.MistStabMilieu or CombatAction.MistStabComboVersRelic or
        CombatAction.WaterMistKick;
}
