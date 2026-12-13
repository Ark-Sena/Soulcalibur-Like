using UnityEngine;

public enum EtatProjection
{
    Libre, Tentative, ProjectionA, SubitProjectionA, ProjectionB, SubitProjectionB,
    PriseRompueB, DechoppeB, PriseRompueA, DechoppeA,
    PriseDividingThrust, SubitDividingThrust, PriseAutumnRequiem, SubitAutumnRequiem,
    DivineGift, SubitDivineGift, GatesOfHell, SubitGatesOfHell, EighthBillOfPunishment, SubitEighthBillOfPunishment,
    RiposteFalsePurification, SubitRiposteFalsePurification
}

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterCombat), typeof(FighterMotor), typeof(FighterImpactResolver))]
[RequireComponent(typeof(FighterRingOut))]
public sealed class FighterProjection : MonoBehaviour
{
    [Header("Profils de Mitsurugi")]
    [SerializeField] private FighterThrowProfile priseA;
    [SerializeField] private FighterThrowProfile priseB;
    [SerializeField] private FighterThrowProfile dechoppeA;
    [SerializeField] private FighterThrowProfile dechoppeB;
    [Header("Prises selon le côté du défenseur")]
    [SerializeField] private FighterThrowProfile priseDos;
    [SerializeField] private FighterThrowProfile priseGauche;
    [SerializeField] private FighterThrowProfile priseDroite;
    [Header("Tentative de face")]
    [SerializeField] private AnimationCurve avanceTentative;
    [SerializeField, Min(0)] private int debutSaisie = 12;
    [SerializeField, Min(1)] private int finSaisie = 13;
    [SerializeField, Min(1)] private int finTentative = 40;
    [SerializeField, Min(0)] private int premierTickDechoppe = 1;
    [Tooltip("Bornes inclusives comptées depuis la première pose à deux.")]
    [SerializeField, Min(0)] private int dernierTickDechoppe = 11;

    private FighterCombat combat;
    private FighterMotor moteur;
    private FighterAttackZone zone;
    private FighterImpactResolver impacts;
    private FighterReaction reaction;
    private FighterRingOut sortie;
    private CharacterController capsule;
    private FighterProjection partenaire;
    private FighterThrowProfile prise;
    private EtatProjection etat;
    private CombatAction bouton;
    private double debut;
    private Vector3 origine;
    private Vector3 decalageDechoppe;
    private Quaternion direction;
    private bool collisionDejaIgnoree;

    public const GroupeFrappe ZonesSaisie = GroupeFrappe.MainDroite | GroupeFrappe.MainGauche |
        GroupeFrappe.AvantBrasDroit | GroupeFrappe.AvantBrasGauche | GroupeFrappe.EpauleDroite | GroupeFrappe.EpauleGauche;

    public bool EnCours => etat != EtatProjection.Libre;
    private bool Saisi => etat == EtatProjection.SubitProjectionA || etat == EtatProjection.SubitProjectionB ||
        (prise != null && prise.GesteDefenseur != EtatProjection.Libre && etat == prise.GesteDefenseur);
    public bool Subie => Saisi || etat == EtatProjection.DechoppeA || etat == EtatProjection.DechoppeB;
    public bool EnPaire => partenaire != null;
    public bool PeutRecevoirCoupDebout => !EnPaire && !Subie;
    public float ProgressionRecuperation => !EnCours || Subie ? 1f :
        Mathf.Clamp01((float)Tick / (etat == EtatProjection.Tentative ? finTentative : prise.FinAttaquant));
    public int Tick => Mathf.RoundToInt((float)((Time.fixedTimeAsDouble - debut) / Time.fixedDeltaTime));
    public EtatProjection EtatAnimator => EnPaire && Tick < 0
        ? (Subie || prise.SurTouche ? EtatProjection.Libre : EtatProjection.Tentative) : etat;

    // Les deux modèles suivent le même instant et le même sol entre deux pas de leurs capsules.
    public bool LireAncrageAffiche(out Pose pose)
    {
        pose = default;
        if (etat == EtatProjection.Libre || etat == EtatProjection.Tentative || Tick < 0) return false;
        float tickAffiche = Mathf.Max(0f, (float)((Time.timeAsDouble - debut) / Time.fixedDeltaTime) - 1f);
        FighterThrowProfile.Trajet trajet = Subie ? prise.Defenseur : prise.Attaquant;
        pose = new Pose(PositionDuTrajet(trajet, tickAffiche), direction * trajet.Rotation(tickAffiche));
        return true;
    }

    private void Awake()
    {
        combat = GetComponent<FighterCombat>();
        moteur = GetComponent<FighterMotor>();
        zone = GetComponent<FighterAttackZone>();
        impacts = GetComponent<FighterImpactResolver>();
        reaction = GetComponent<FighterReaction>();
        sortie = GetComponent<FighterRingOut>();
        capsule = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        zone.PoseEvaluee += EssayerSaisie;
        reaction.CoupRecu += Annuler;
        sortie.SortieDuRing += Annuler;
    }

    private void OnDisable()
    {
        zone.PoseEvaluee -= EssayerSaisie;
        reaction.CoupRecu -= Annuler;
        sortie.SortieDuRing -= Annuler;
        Annuler();
    }

    public void Tenter(CombatAction commande)
    {
        if (!isActiveAndEnabled || !combat.PeutCommencerProjection || Time.timeScale <= 0f) return;
        prise = commande == CombatAction.Horizontal ? priseA : priseB;
        if (prise == null) return;
        combat.InterrompreAttaque();
        bouton = commande;
        debut = Time.fixedTimeAsDouble;
        etat = EtatProjection.Tentative;
    }

    public void EssayerDechoppe(CombatAction commande)
    {
        if (!Saisi || !EnPaire || prise.SurTouche || prise == priseDos || commande != bouton ||
            Tick < premierTickDechoppe || Tick > dernierTickDechoppe) return;

        bool horizontale = commande == CombatAction.Horizontal;
        FighterThrowProfile liberation = horizontale ? dechoppeA : dechoppeB;
        if (liberation == null) return;

        partenaire.LancerPaire(liberation,
            horizontale ? EtatProjection.PriseRompueA : EtatProjection.PriseRompueB,
            horizontale ? EtatProjection.DechoppeA : EtatProjection.DechoppeB, 0);

        // Les deux reculs partent de l'écartement réel au moment de la déchoppe.
        decalageDechoppe = transform.position - PositionDuTrajet(liberation.Defenseur, 0);
        decalageDechoppe.y = 0f;
    }

    private void FixedUpdate()
    {
        if (!EnCours) return;

        int tick = Tick;
        if (etat == EtatProjection.Tentative)
        {
            AvancerTentative(tick);
            return;
        }
        if (tick < 0) return;

        if (!EnPaire)
        {
            AvancerSeul(tick);
            return;
        }

        // Pendant la prise, l'attaquant déplace les deux capsules au même tick.
        if (!Subie) AvancerPaire(tick);
    }

    private void AvancerTentative(int tick)
    {
        float pas = avanceTentative.Evaluate(tick) - avanceTentative.Evaluate(tick - 1);
        moteur.Deplacer(transform.forward * pas);
        if (tick >= finTentative) Annuler();
    }

    // Une fois séparés, chacun termine son propre clip.
    private void AvancerSeul(int tick)
    {
        Placer(Subie ? prise.Defenseur : prise.Attaquant, tick);
        if (tick >= (Subie ? prise.FinDefenseur : prise.FinAttaquant))
            TerminerRole();
    }

    private void AvancerPaire(int tick)
    {
        origine += Placer(prise.Attaquant, tick);
        origine.y = (transform.position.y + partenaire.transform.position.y) * 0.5f;
        partenaire.origine = origine;

        if (prise.TickEjection > 0 && tick == prise.TickEjection)
            partenaire.moteur.AutoriserFranchissement();

        // Si le défenseur bute contre un mur, décale le repère partagé pour garder l'écart intact.
        Vector3 obstacle = partenaire.Placer(prise.Defenseur, tick);
        if (obstacle.sqrMagnitude > 0.000001f)
        {
            origine += obstacle;
            partenaire.origine = origine;
            Placer(prise.Attaquant, tick);
        }

        int degats = prise.DegatsAuTick(tick);
        if (degats > 0)
        {
            partenaire.impacts.RecevoirDegatsProjection(degats);
            if (!combat.Adversaire.EstVivant)
            {
                Annuler();
                return;
            }
        }

        if (tick >= Mathf.Min(prise.FinAttaquant, prise.FinDefenseur))
        {
            FighterProjection defenseur = partenaire;
            Detacher();
            if (tick >= prise.FinAttaquant) etat = EtatProjection.Libre;
            if (tick >= prise.FinDefenseur || (defenseur.Saisi && !prise.SurTouche))
                defenseur.TerminerRole();
        }
    }

    private void TerminerRole()
    {
        bool tombe = Saisi;
        PostureAuSol reception = prise.GesteDefenseur != EtatProjection.Libre
            ? prise.Reception
            : (etat == EtatProjection.SubitProjectionA ? PostureAuSol.Dos : PostureAuSol.Ventre);
        etat = EtatProjection.Libre;
        if (tombe && TryGetComponent(out FighterGroundRecovery sol)) sol.Tomber(reception);
    }

    private void EssayerSaisie()
    {
        if (etat != EtatProjection.Tentative || Tick < debutSaisie || Tick > finSaisie) return;
        FighterHealth cible = combat.Adversaire;
        if (cible == null || !cible.TryGetComponent(out FighterProjection autre) || !PeutSaisir(autre)) return;

        prise = ChoisirPriseSelonCote(autre);
        if (prise == null) return;

        Saisir(autre);
        autre.bouton = bouton;
        bool horizontale = bouton == CombatAction.Horizontal;
        EtatProjection roleAttaquant = prise.GesteAttaquant != EtatProjection.Libre
            ? prise.GesteAttaquant
            : (horizontale ? EtatProjection.ProjectionA : EtatProjection.ProjectionB);
        EtatProjection roleDefenseur = prise.GesteAttaquant != EtatProjection.Libre
            ? prise.GesteDefenseur
            : (horizontale ? EtatProjection.SubitProjectionA : EtatProjection.SubitProjectionB);
        LancerPaire(prise, roleAttaquant, roleDefenseur, 1);
    }

    private bool PeutSaisir(FighterProjection autre) =>
        autre.isActiveAndEnabled && !autre.Subie && !autre.EnPaire &&
        autre.reaction.PeutAgir && autre.impacts.PeutRecevoirImpact(AttackHeight.High) &&
        zone.Touche(autre.zone, ZonesSaisie);

    private FighterThrowProfile ChoisirPriseSelonCote(FighterProjection autre)
    {
        Vector3 positionLocale = autre.transform.InverseTransformPoint(transform.position);
        if (Mathf.Abs(positionLocale.x) > Mathf.Abs(positionLocale.z))
            return positionLocale.x < 0f ? priseGauche : priseDroite;
        if (positionLocale.z < 0f)
            return priseDos;
        return prise;
    }

    public bool SaisirApresTouche(FighterProjection cible, FighterThrowProfile profil)
    {
        if (!isActiveAndEnabled || !cible.isActiveAndEnabled || EnCours || cible.EnPaire || !profil.SurTouche) return false;
        Vector3 ecart = cible.transform.position - transform.position;
        ecart.y = 0f;
        if (ecart.sqrMagnitude > profil.PorteeSurTouche * profil.PorteeSurTouche) return false;

        combat.InterrompreAttaque();
        cible.reaction.Reinitialiser();
        Saisir(cible);
        LancerPaire(profil, profil.GesteAttaquant, profil.GesteDefenseur, 1);
        return true;
    }

    private void Saisir(FighterProjection autre)
    {
        autre.combat.InterrompreAttaque();
        moteur.ArreterRecul();
        autre.moteur.ArreterRecul();
        moteur.OrienterVers(autre.transform.position);
        partenaire = autre;
        autre.partenaire = this;
        collisionDejaIgnoree = Physics.GetIgnoreCollision(capsule, autre.capsule);
        autre.collisionDejaIgnoree = collisionDejaIgnoree;
        Physics.IgnoreCollision(capsule, autre.capsule, true);
    }

    private void LancerPaire(FighterThrowProfile profil, EtatProjection role, EtatProjection roleCible, int delai)
    {
        origine = transform.position;
        direction = transform.rotation;
        debut = Time.fixedTimeAsDouble + delai * (double)Time.fixedDeltaTime;
        partenaire.origine = origine;
        partenaire.direction = direction;
        partenaire.debut = debut;
        decalageDechoppe = Vector3.zero;
        partenaire.decalageDechoppe = Vector3.zero;
        prise = profil;
        partenaire.prise = profil;
        etat = role;
        partenaire.etat = roleCible;
    }

    private Vector3 Placer(FighterThrowProfile.Trajet trajet, int tick)
    {
        Vector3 cible = PositionDuTrajet(trajet, tick);
        cible.y = transform.position.y;
        moteur.Deplacer(cible - transform.position);
        transform.rotation = direction * trajet.Rotation(tick);
        Vector3 ecart = transform.position - cible;
        ecart.y = 0f;
        return ecart;
    }

    private Vector3 PositionDuTrajet(FighterThrowProfile.Trajet trajet, float tick) =>
        origine + direction * trajet.Position(tick) + decalageDechoppe;

    private void Detacher()
    {
        Physics.IgnoreCollision(capsule, partenaire.capsule, collisionDejaIgnoree);
        partenaire.partenaire = null;
        partenaire = null;
    }

    private void Annuler()
    {
        if (EnPaire)
        {
            partenaire.etat = EtatProjection.Libre;
            Detacher();
        }
        etat = EtatProjection.Libre;
    }
}
