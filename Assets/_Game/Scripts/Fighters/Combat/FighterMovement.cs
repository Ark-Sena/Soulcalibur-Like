using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(FighterMotor))]
public class FighterMovement : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private FighterInput commandes;
    [SerializeField] private FighterModel modele;
    [FormerlySerializedAs("opponent")]
    [SerializeField] private Transform adversaire;

    [Header("Déplacement")]
    [FormerlySerializedAs("minimumDistance")]
    [SerializeField, Min(0.01f)] private float distanceMinimale = 0.7f;
    [Tooltip("Vitesse maximale de poussée au corps à corps pendant une avancée, en mètres par seconde.")]
    [SerializeField, Min(0f)] private float vitessePoussee = 2.8f;
    [Tooltip("Tolérance d'orientation au repos en degrés, réglée sur les essais de Kaminoi.")]
    [SerializeField, Range(0f, 20f)] private float toleranceOrientationRepos = 7.5f;
    [Tooltip("Délai entre deux appuis avant ou arrière pour lancer la course (réglage du prototype, en secondes).")]
    [SerializeField, Range(0.1f, 0.5f)] private float delaiDoubleAppui = 0.25f;

    private Transform cameraDeplacement;
    private FighterMotor moteur;
    private FighterMotor moteurAdversaire;
    private Vector2 derniereDirection;
    private FighterFootwork pas;
    private float coteAdversaire = 1f;
    private FighterCombat combat;
    private FighterReaction reaction;
    private FighterGuard garde;
    private FighterRingOut sortieRing;
    private bool contreObstacle;
    private int ticksEnAttente;

    // Vitesse après collision, exprimée dans le repère du combattant (droite, avant).
    private Vector2 VitesseLocale { get; set; }
    public PasCombat PasActuel => contreObstacle || pas == null ? PasCombat.Marche : pas.Pas;
    public bool PasAccepteGarde => contreObstacle || pas == null || pas.AccepteGarde;
    public Vector2 VitesseAnimation => Vector2.ClampMagnitude(VitesseLocale, 1f);

    private void Awake()
    {
        moteur = GetComponent<FighterMotor>();
        combat = GetComponent<FighterCombat>();
        reaction = GetComponent<FighterReaction>();
        garde = GetComponent<FighterGuard>();
        sortieRing = GetComponent<FighterRingOut>();

        if (commandes == null || adversaire == null || modele == null)
        {
            Debug.LogError("FighterMovement : renseigner les commandes, l’adversaire et le modèle.", this);
            enabled = false;
            return;
        }

        pas = new FighterFootwork(modele, delaiDoubleAppui);
        moteurAdversaire = adversaire.GetComponent<FighterMotor>();
        Camera cameraPrincipale = Camera.main;
        cameraDeplacement = cameraPrincipale != null ? cameraPrincipale.transform : null;
    }

    private void OnDisable()
    {
        ticksEnAttente = 0;
        derniereDirection = Vector2.zero;
        pas?.Reinitialiser();
        VitesseLocale = Vector2.zero;
        if (moteur != null) moteur.ArreterRecul();
    }

    // L’Input System lit le stick au début de la frame. Consommer les ticks après FighterInput
    // donne le même départ à 50 et 60 FPS sans ajouter un tick entre l’appui et le mouvement.
    private void FixedUpdate() => ticksEnAttente++;

    private void Update()
    {
        while (ticksEnAttente > 0)
        {
            ticksEnAttente--;
            AvancerUnTick();
        }
    }

    private void AvancerUnTick()
    {
        if (commandes == null || adversaire == null) return;
        VitesseLocale = Vector2.zero;
        contreObstacle = false;

        if ((sortieRing != null && sortieRing.EstSortiDuRing) ||
            (combat != null && combat.Occupe) || (reaction != null && !reaction.PeutAgir))
        {
            derniereDirection = Vector2.zero;
            pas?.Reinitialiser();
            return;
        }

        // G reste prioritaire sur une nouvelle direction pendant la fin d'un pas bref.
        bool demandeGarde = garde != null && garde.isActiveAndEnabled && commandes.Guard;
        bool immobile = demandeGarde || commandes.AccroupiSansGarde;
        DeplacerAutourAdversaire(immobile ? Vector2.zero : commandes.Deplacement, Time.fixedDeltaTime);
    }

    public bool EssayerEjection(Vector3 avantAttaquant, FighterAttackProfile.Ejection sortie)
    {
        if (!isActiveAndEnabled) return false;
        Vector3 axe = Quaternion.AngleAxis(sortie.angle, Vector3.up) * avantAttaquant;
        return moteur.EssayerEjection(axe, sortie.distanceBord, sortie.trajet);
    }

    public bool EssayerEjectionParRecul(Vector3 trajet)
    {
        if (!isActiveAndEnabled || (sortieRing != null && sortieRing.EstSortiDuRing)) return false;
        return moteur.EssayerEjectionParRecul(trajet);
    }

    public void AppliquerPoussee(Vector3 trajet)
    {
        if (!isActiveAndEnabled || (sortieRing != null && sortieRing.EstSortiDuRing)) return;
        moteur.Reculer(trajet);
    }

    private void DeplacerAutourAdversaire(Vector2 entree, float tempsEcoule)
    {
        Vector3 positionAvant = transform.position;
        entree = Vector2.ClampMagnitude(entree, 1f);

        // Direction horizontale allant de l’adversaire vers ce combattant.
        Vector3 ecart = transform.position - adversaire.position;
        ecart.y = 0f;
        float distance = ecart.magnitude;
        Vector3 directionExterieure = distance > 0.001f ? ecart / distance : Vector3.back;

        if (entree != Vector2.zero && entree != derniereDirection)
            coteAdversaire = LireCoteAdversaire(-directionExterieure);
        derniereDirection = entree;

        // Direction locale : X vers la droite du combattant, Y vers son adversaire.
        Vector2 locale = new Vector2(-entree.y, entree.x) * coteAdversaire;
        Vector2 trajet = Vector2.zero;
        if (garde != null && garde.GardeActive) pas.Reinitialiser();
        else trajet = pas.Avancer(locale, distance <= distanceMinimale + 0.1f);

        if (trajet.sqrMagnitude > 0f)
            ExecuterDeplacement(locale, trajet, distance, positionAvant, directionExterieure, tempsEcoule);

        // Conserve l'orientation face à l'adversaire pendant le déplacement et le freinage.
        if (entree != Vector2.zero || trajet != Vector2.zero ||
            Vector3.Angle(transform.forward, -directionExterieure) > toleranceOrientationRepos)
            moteur.OrienterVers(transform.position - directionExterieure);

        // La vitesse affichée tient compte du trajet réellement parcouru après les collisions.
        Vector3 vitesse = transform.InverseTransformDirection((transform.position - positionAvant) / tempsEcoule);
        VitesseLocale = new Vector2(vitesse.x, vitesse.z);
    }

    private void ExecuterDeplacement(Vector2 locale, Vector2 trajet, float distance,
        Vector3 positionAvant, Vector3 directionExterieure, float tempsEcoule)
    {
        bool tourne = locale.x != 0f;
        float contact = distanceMinimale;
        if (tourne && trajet.y > 0f)
        {
            // Près du corps, les pas contournent l'adversaire et le poussent moins vite.
            contact *= 0.92f;
            float libre = Mathf.InverseLerp(contact, 1.65f, distance);
            float pasAuContact = locale.y > 0f ? 0.45f : 0.65f;
            trajet.x *= Mathf.Lerp(pasAuContact, 1f, libre);
            trajet.y *= Mathf.Lerp(0.34f, 1f, libre);
        }

        // De côté, l'épaule peut pousser avant que les deux racines soient au contact.
        float porteePoussee = tourne ? distanceMinimale + 0.2f : contact;
        float excedent = trajet.y - Mathf.Max(0f, distance - porteePoussee);
        if (excedent > 0f && locale != Vector2.zero && moteurAdversaire != null)
        {
            float limite = tourne ? vitessePoussee * 0.3f : vitessePoussee;
            moteurAdversaire.PousserAuSol(-directionExterieure * Mathf.Min(excedent, limite * tempsEcoule));
            distance = Vector3.Dot(positionAvant - adversaire.position, directionExterieure);
        }

        Vector3 destination = CalculerDestination(trajet, distance, contact, directionExterieure);
        moteur.Deplacer(destination - positionAvant);

        Vector3 pasEffectue = transform.position - positionAvant;
        pasEffectue.y = 0f;
        contreObstacle = trajet.magnitude > 0.05f * tempsEcoule &&
            pasEffectue.sqrMagnitude < trajet.sqrMagnitude * 0.01f;
    }

    private Vector3 CalculerDestination(Vector2 trajet, float distance, float contact, Vector3 directionExterieure)
    {
        float rayon = Mathf.Max(Mathf.Min(contact, distance), distance - trajet.y);
        // Une longueur parcourue sur un cercle devient un angle en degrés.
        float angle = -trajet.x / Mathf.Max(distance, contact) * Mathf.Rad2Deg;
        Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * directionExterieure;
        Vector3 destination = adversaire.position + direction * rayon;
        destination.y = transform.position.y;
        return destination;
    }

    public bool EstVersArriere(float axeHorizontal)
    {
        if (axeHorizontal == 0f || adversaire == null) return false;
        Vector3 versAdversaire = adversaire.position - transform.position;
        versAdversaire.y = 0f;
        return axeHorizontal * LireCoteAdversaire(versAdversaire.normalized) < 0f;
    }

    private float LireCoteAdversaire(Vector3 directionVersAdversaire)
    {
        // Une nouvelle direction reprend le côté actuel, même après un changement sans retour au neutre.
        Vector3 droiteCamera = cameraDeplacement != null ? cameraDeplacement.right : Vector3.right;
        droiteCamera.y = 0f;
        float cote = Vector3.Dot(directionVersAdversaire, droiteCamera.normalized);

        // Si les combattants sont alignés en profondeur, garde le côté précédent.
        return Mathf.Abs(cote) > 0.05f ? Mathf.Sign(cote) : coteAdversaire;
    }
}
