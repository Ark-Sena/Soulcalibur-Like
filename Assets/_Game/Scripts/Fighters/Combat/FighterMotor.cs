using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class FighterMotor : MonoBehaviour
{
    // Fraction d'impulsion horizontale conservée à chaque tick de simulation (50 Hz).
    private const float AmortissementRecul = 0.8545f;
    private const float AmortissementInertiePoussee = 0.9f;
    private const float FrequencePal = 50f;
    private const float VitessePlaquageSol = -2f;
    private const float VitesseChuteMaximale = -50f;
    private const float VitesseGlissadeParoi = 2f;

    [Header("Bords franchissables lors d'un recul")]
    [SerializeField] private LayerMask limitesFranchissables;
    [SerializeField, Min(0f)] private float dureeFranchissement = 0.75f;

    private CharacterController controleur;
    private FighterRingOut sortieRing;
    private float vitesseVerticale;
    private int exclusionsInitiales;
    private int calquesDecor;
    private bool franchissementEnCours;
    private bool bordFranchi;
    private float finFranchissement;
    private float hauteurDuBord;
    private Vector3 normaleBord;
    private Vector3 glissementParoi;

    // Au-delà d'une marche, la capsule a quitté le plateau, même si elle frôle un mur incliné.
    public bool BasculeHorsRing => (sortieRing != null && sortieRing.EstSortiDuRing) ||
        (franchissementEnCours && transform.position.y < hauteurDuBord - controleur.stepOffset);

    // Le centre franchit le bord avant que la capsule perde complètement son appui.
    public bool BordFranchi => bordFranchi || BasculeHorsRing;
    public event System.Action Repositionne;

    // Recul d'impact ou de blocage (courbe analytique interpolée entre ticks à 50 Hz).
    private Vector3 trajetRecul;
    private AnimationCurve trajetSortie;
    private double debutRecul;
    private float progressionRecul;

    // Glissade résiduelle après une poussée au corps à corps.
    private Vector3 pasInertie;
    private double dernierTickPoussee;

    private void Awake()
    {
        controleur = GetComponent<CharacterController>();
        exclusionsInitiales = controleur.excludeLayers;
        calquesDecor = ~LayerMask.GetMask("Combattants");
        sortieRing = GetComponent<FighterRingOut>();
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return;

        AvancerRecul();
        AppliquerGravite();

        if (franchissementEnCours && trajetRecul == Vector3.zero && Time.time >= finFranchissement &&
            controleur.isGrounded && !BasculeHorsRing)
            RestaurerLimites();
    }

    // Exécuté après FighterMovement.Update() pour ne freiner la poussée qu'une fois le contact rompu.
    private void LateUpdate() => AvancerInertiePoussee();

    public void Deplacer(Vector3 deplacement)
    {
        if (controleur == null || !controleur.enabled || !gameObject.activeInHierarchy) return;
        Vector3 avant = transform.position;
        controleur.Move(deplacement);
        if (franchissementEnCours && !bordFranchi)
            bordFranchi = Physics.Linecast(avant, transform.position, limitesFranchissables, QueryTriggerInteraction.Ignore);
    }

    public void PousserAuSol(Vector3 deplacement)
    {
        if (!controleur.isGrounded || franchissementEnCours || trajetRecul != Vector3.zero) return;
        if (sortieRing != null && sortieRing.EstSortiDuRing) return;

        Vector3 avant = transform.position;
        Deplacer(deplacement);
        pasInertie = transform.position - avant;
        pasInertie.y = 0f;
        dernierTickPoussee = Time.fixedTimeAsDouble;
    }

    public void Replacer(Vector3 position, Quaternion rotation)
    {
        // Une remise en place de round ne doit pas balayer le trajet jusqu'au départ.
        if (controleur == null)
        {
            controleur = GetComponent<CharacterController>();
            exclusionsInitiales = controleur.excludeLayers;
            calquesDecor = ~LayerMask.GetMask("Combattants");
        }
        bool etaitActif = controleur.enabled;
        controleur.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        if (TryGetComponent(out FighterAttackZone zone)) zone.OublierPose();
        vitesseVerticale = 0f;
        ArreterRecul();
        controleur.enabled = etaitActif;
        Repositionne?.Invoke();
    }

    public void Reculer(Vector3 deplacement)
    {
        // Si le combattant a déjà franchi un bord ouvert, ne pas refermer la limite en plein vol.
        if (BordFranchi)
        {
            trajetSortie = null;
            pasInertie = Vector3.zero;
        }
        else
        {
            ArreterRecul();
        }
        deplacement.y = 0f;
        if (deplacement.sqrMagnitude < 0.00000001f) return;

        trajetRecul = deplacement;
        debutRecul = Time.timeAsDouble;
        progressionRecul = 0f;
    }

    // Autorise la sortie hors du ring si la poussée traverse un bord ouvert sans rencontrer de mur.
    public bool EssayerEjection(Vector3 axe, float distanceBord, AnimationCurve sortie)
    {
        // Au centre et contre un mur, conserver la poussée habituelle du coup.
        if (distanceBord <= 0f || sortie == null || sortie.length < 2) return false;
        float distance = sortie[sortie.length - 1].value;
        // À 60° de la normale, le rayon parcourt deux fois la distance perpendiculaire.
        if (!PreparerTrajetSortie(axe, distance, distanceBord, 2f * distanceBord, 0f,
            out Vector3 trajet, out Vector3 normale))
            return false;

        Reculer(trajet / distance);
        trajetSortie = sortie;
        normaleBord = normale;
        AutoriserFranchissement();
        return true;
    }

    // Autorise la sortie hors du ring lorsque le recul naturel d'un impact dépasse un bord ouvert.
    public bool EssayerEjectionParRecul(Vector3 poussee)
    {
        poussee.y = 0f;
        float distance = poussee.magnitude;
        if (distance <= 0.001f) return false;
        Vector3 axe = poussee / distance;
        // Évite qu'une glissade presque parallèle au bord (> ~70°) n'aspire le combattant dans le vide.
        if (!PreparerTrajetSortie(axe, distance, distance, distance, 0.35f,
            out Vector3 trajet, out Vector3 normale))
            return false;

        Reculer(trajet);
        normaleBord = normale;
        AutoriserFranchissement();
        return true;
    }

    private bool PreparerTrajetSortie(Vector3 axe, float distance, float distanceBord, float porteeRayon,
        float cosAngleMin, out Vector3 trajet, out Vector3 normale)
    {
        trajet = Vector3.zero;
        normale = Vector3.zero;
        // Les parois ignorées par la caméra (Ignore Raycast) restent des murs pour les joueurs.
        int decor = calquesDecor;
        if (!Physics.Raycast(controleur.bounds.center, axe, out RaycastHit bord, porteeRayon,
            decor, QueryTriggerInteraction.Ignore)) return false;
        if ((limitesFranchissables & (1 << bord.collider.gameObject.layer)) == 0) return false;

        normale = Vector3.ProjectOnPlane(-bord.normal, Vector3.up).normalized;
        float alignement = Vector3.Dot(axe, normale);
        float distanceNormale = bord.distance * alignement;
        if (alignement <= cosAngleMin || distanceNormale <= 0f || distanceNormale > distanceBord || distance <= distanceNormale)
            return false;

        // Compléter seulement le déplacement perpendiculaire au bord, sans allonger la glissade latérale.
        float marge = controleur.radius + controleur.skinWidth;
        trajet = axe * distance;
        trajet += normale * Mathf.Max(0f, distanceNormale + marge - Vector3.Dot(trajet, normale));

        int solides = decor & ~limitesFranchissables.value;
        trajet = DegagerRebord(trajet, normale, solides);

        // Le dégagement ne doit pas permettre de contourner un mur sur l'axe du coup.
        // Après le bord, le contrôleur gère les contacts réels avec le décor en contrebas.
        Vector3 centre = controleur.bounds.center;
        float demiHauteur = controleur.bounds.extents.y;
        Vector3 hauteur = Vector3.up * (demiHauteur - controleur.radius);
        Vector3 bas = centre - hauteur + Vector3.up * controleur.stepOffset;
        bool MurAvantBord(Vector3 direction, float passage) =>
            Physics.CapsuleCast(bas, centre + hauteur, controleur.radius, direction,
                out _, passage, solides, QueryTriggerInteraction.Ignore);

        if (MurAvantBord(axe, bord.distance)) return false;
        Vector3 direction = trajet.normalized;
        if (direction != axe && MurAvantBord(direction, distanceNormale / Vector3.Dot(direction, normale)))
            return false;

        return true;
    }

    private Vector3 DegagerRebord(Vector3 trajet, Vector3 normale, int solides)
    {
        // Sonder le volume des pieds par pas de 5 cm, jusqu'à 40 cm de débord.
        Vector3 centre = controleur.bounds.center;
        float profondeur = controleur.height / 2f + controleur.stepOffset;
        for (int i = 0; i < 8; i++)
        {
            if (!Physics.SphereCast(centre + trajet, controleur.radius, Vector3.down, out _,
                profondeur, solides, QueryTriggerInteraction.Ignore)) break;

            trajet += normale * 0.05f;
        }
        return trajet;
    }

    private void OnControllerColliderHit(ControllerColliderHit contact)
    {
        if (!franchissementEnCours || !BordFranchi || contact.normal.y <= 0f || contact.normal.y >= 0.7f)
            return;

        // Après le bord, une paroi inclinée peut retenir les pieds. Glisser le long
        // du bord tant que le contact persiste, sans repousser le joueur sur le plateau.
        Vector3 tangente = Vector3.Cross(Vector3.up, normaleBord);
        glissementParoi = Vector3.Project(contact.normal, tangente).normalized;
    }

    public void AutoriserFranchissement()
    {
        franchissementEnCours = true;
        hauteurDuBord = transform.position.y;
        finFranchissement = Time.time + dureeFranchissement;
        controleur.excludeLayers = exclusionsInitiales | limitesFranchissables.value;
    }

    public void OrienterVers(Vector3 cible, float angleMaximal = 180f, float proportion = 1f)
    {
        Vector3 direction = cible - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.000001f) return;

        Quaternion orientation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), proportion);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, orientation, angleMaximal);
    }

    public void ArreterRecul()
    {
        trajetRecul = Vector3.zero;
        trajetSortie = null;
        pasInertie = Vector3.zero;
        RestaurerLimites();
    }

    private void AppliquerGravite()
    {
        // Reste au contact du sol, même lorsque les commandes sont désactivées.
        vitesseVerticale = controleur.isGrounded && vitesseVerticale < 0f
            ? VitessePlaquageSol
            : Mathf.Max(vitesseVerticale + Physics.gravity.y * Time.deltaTime, VitesseChuteMaximale);
        Vector3 glissement = glissementParoi * VitesseGlissadeParoi;
        glissementParoi = Vector3.zero;
        Deplacer((Vector3.up * vitesseVerticale + glissement) * Time.deltaTime);

        // Tant que les pieds accrochent après le passage du centre, aider la capsule
        // à quitter le rebord à 1 m/s, uniquement pendant la poussée d'éjection.
        if (bordFranchi && controleur.isGrounded && !BasculeHorsRing && trajetRecul != Vector3.zero)
            Deplacer(normaleBord * Time.deltaTime);
    }

    private void AvancerRecul()
    {
        if (trajetRecul == Vector3.zero) return;

        float ticks = (float)((Time.timeAsDouble - debutRecul) * FrequencePal);
        if (trajetSortie != null)
        {
            float distance = trajetSortie.Evaluate(ticks);
            Deplacer(trajetRecul * (distance - progressionRecul));
            progressionRecul = distance;
            if (ticks >= trajetSortie[trajetSortie.length - 1].time)
                trajetRecul = Vector3.zero;
            return;
        }

        int tick = Mathf.FloorToInt(ticks);
        // Somme des impulsions à 50 Hz, interpolée entre deux positions de simulation.
        float restant = Mathf.Pow(AmortissementRecul, tick) * Mathf.Lerp(1f, AmortissementRecul, ticks - tick);
        float progression = restant < 0.0001f ? 1f : 1f - restant;

        Deplacer(trajetRecul * (progression - progressionRecul));
        progressionRecul = progression;

        if (progression >= 1f || (sortieRing != null && sortieRing.EstSortiDuRing))
            trajetRecul = Vector3.zero;
    }

    private void AvancerInertiePoussee()
    {
        if (pasInertie == Vector3.zero) return;

        int ticks = Mathf.RoundToInt((float)((Time.fixedTimeAsDouble - dernierTickPoussee) / Time.fixedDeltaTime));
        for (int i = 0; i < ticks; i++)
        {
            pasInertie *= AmortissementInertiePoussee;
            if (pasInertie.sqrMagnitude < 0.000001f)
            {
                pasInertie = Vector3.zero;
                break;
            }
            Deplacer(pasInertie);
        }
        dernierTickPoussee = Time.fixedTimeAsDouble;
    }

    private void RestaurerLimites()
    {
        franchissementEnCours = false;
        bordFranchi = false;
        normaleBord = Vector3.zero;
        glissementParoi = Vector3.zero;
        if (controleur != null) controleur.excludeLayers = exclusionsInitiales;
    }

    private void OnDisable() => ArreterRecul();
}
