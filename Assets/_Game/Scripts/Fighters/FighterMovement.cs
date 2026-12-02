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
    [SerializeField, Min(0.01f)] private float distanceMinimale = 1f;
    [Tooltip("Délai entre deux appuis avant ou arrière pour lancer la course (réglage du prototype, en secondes).")]
    [SerializeField, Range(0.1f, 0.5f)] private float delaiDoubleAppui = 0.25f;

    private Transform cameraDeplacement;
    private FighterMotor moteur;
    private Vector2 derniereDirection;
    private FighterFootwork pas;
    private float coteAdversaire = 1f;
    private FighterCombat combat;
    private FighterReaction reaction;
    private FighterGuard garde;
    private FighterRingOut sortieRing;

    // Vitesse après collision, exprimée dans le repère du combattant (droite, avant).
    public Vector2 VitesseLocale { get; private set; }
    public PasCombat PasActuel => pas?.Pas ?? PasCombat.Marche;
    public bool PasAccepteGarde => pas == null || pas.AccepteGarde;
    public Vector2 VitesseAnimation => new Vector2(
        VitesseLocale.x / Mathf.Max(0.01f, modele.VitesseLaterale),
        VitesseLocale.y / Mathf.Max(0.01f, VitesseLongitudinale(VitesseLocale.y)));

    private float VitesseLongitudinale(float direction) =>
        direction < 0f ? modele.VitesseArriere : modele.VitesseAvant;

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
        Camera cameraPrincipale = Camera.main;
        cameraDeplacement = cameraPrincipale != null ? cameraPrincipale.transform : null;
    }

    private void OnDisable()
    {
        derniereDirection = Vector2.zero;
        pas?.Reinitialiser();
        VitesseLocale = Vector2.zero;
        if (moteur != null) moteur.ArreterRecul();
    }

    private void Update()
    {
        if (commandes == null || adversaire == null || Time.deltaTime <= 0f) return;
        VitesseLocale = Vector2.zero;

        if ((sortieRing != null && sortieRing.EstSortiDuRing) ||
            (combat != null && combat.AttaqueEnCours) || (reaction != null && !reaction.PeutAgir))
        {
            derniereDirection = Vector2.zero;
            pas?.Reinitialiser();
            return;
        }

        // G reste prioritaire sur une nouvelle direction pendant la fin d'un pas bref.
        bool demandeGarde = garde != null && garde.isActiveAndEnabled && commandes.Guard;
        DeplacerAutourAdversaire(demandeGarde ? Vector2.zero : commandes.Deplacement, Time.deltaTime);
    }

    public void AppliquerPoussee(Vector3 trajet, bool autoriseEjection = false)
    {
        if (!isActiveAndEnabled || (sortieRing != null && sortieRing.EstSortiDuRing)) return;
        moteur.Reculer(trajet, autoriseEjection);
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
        Vector2 vitesseMarche = new Vector2(locale.x * modele.VitesseLaterale, locale.y * VitesseLongitudinale(locale.y));
        Vector2 trajet = Vector2.zero;
        if (garde != null && garde.GardeActive) pas.Reinitialiser();
        else trajet = pas.Avancer(locale, vitesseMarche, tempsEcoule);

        if (trajet.sqrMagnitude > 0f)
        {
            Vector3 destination = CalculerDestination(trajet, distance, directionExterieure);
            moteur.Deplacer(destination - positionAvant);
            // Un obstacle termine le pas. Une pose presque immobile du clip peut continuer.
            if (PasActuel != PasCombat.Marche && trajet.magnitude > 0.05f * tempsEcoule)
            {
                Vector3 pasEffectue = transform.position - positionAvant;
                pasEffectue.y = 0f;
                if (pasEffectue.sqrMagnitude < trajet.sqrMagnitude * 0.01f)
                    pas.Reinitialiser(locale);
            }
        }

        OrienterEtMesurerVitesse(positionAvant, tempsEcoule);
    }

    private Vector3 CalculerDestination(Vector2 trajet, float distance, Vector3 directionExterieure)
    {
        float rayon = Mathf.Max(distanceMinimale, distance - trajet.y);
        // Une longueur parcourue sur un cercle devient un angle en degrés.
        float angle = -trajet.x / Mathf.Max(distance, distanceMinimale) * Mathf.Rad2Deg;
        Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * directionExterieure;
        Vector3 destination = adversaire.position + direction * rayon;
        destination.y = transform.position.y;
        return destination;
    }

    private void OrienterEtMesurerVitesse(Vector3 positionAvant, float tempsEcoule)
    {
        Vector3 directionAdversaire = adversaire.position - transform.position;
        directionAdversaire.y = 0f;
        if (directionAdversaire.sqrMagnitude > 0.000001f)
            transform.rotation = Quaternion.LookRotation(directionAdversaire, Vector3.up);

        // La vitesse affichée tient compte du trajet réellement parcouru après les collisions.
        Vector3 vitesse = transform.InverseTransformDirection((transform.position - positionAvant) / tempsEcoule);
        VitesseLocale = new Vector2(vitesse.x, vitesse.z);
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
