using UnityEngine;

// BattleCamera appelle cette protection après avoir interpolé le suivi des combattants.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class ProtectionCamera : MonoBehaviour
{
    private struct CadreRecherche
    {
        public Vector3 cible, origine, horizontal;
        public float inclinaison, distance, rayon;
    }

    [Tooltip("Sphère de la caméra, en mode trigger et désactivée au repos.")]
    [SerializeField] private SphereCollider volumeProtection;
    [Tooltip("Espace conservé autour de la caméra. Le plan proche est également protégé.")]
    [SerializeField, Min(0.01f)] private float rayonProtection = 0.25f;
    [Tooltip("Vitesse de retour au cadrage normal après un obstacle, en unités par seconde.")]
    [SerializeField, Min(0.1f)] private float vitesseRetour = 6f;
    [Tooltip("Place réservée autour de la capsule et au-dessus de la tête pour l'équipement, en mètres.")]
    [SerializeField, Min(0f)] private float margeEquipement = 0.4f;

    private Camera cameraVue;
    private CharacterController formeBleue;
    private CharacterController formeRouge;
    private readonly Bounds[] volumesCombattants = new Bounds[2];
    private Vector3 pointPiedsBleus;
    private Vector3 pointPiedsRouges;
    private Collider[] chevauchementsDecor = new Collider[16];
    private int calquesDecor;
    private float rapprochementDecor;
    private float elevationDecor;
    private float margeVolume;
    private FighterAttackZone equipementBleu, equipementRouge;
    private float reculEquipement;
    private bool cadrerBleu, cadrerRouge;
    private float transitionSortie;

    internal bool EstConfiguree => volumeProtection != null;

    internal void Reinitialiser(Camera vue, Transform combattantBleu, Transform combattantRouge, int calquesSol)
    {
        cameraVue = vue;
        calquesDecor = calquesSol & Physics.DefaultRaycastLayers;
        formeBleue = combattantBleu.GetComponent<CharacterController>();
        formeRouge = combattantRouge.GetComponent<CharacterController>();
        ParoisCamera parois = FindAnyObjectByType<ParoisCamera>();
        margeVolume = parois != null ? Mathf.Min(margeEquipement, parois.MargeCadrage) : margeEquipement;
        equipementBleu = parois != null ? combattantBleu.GetComponent<FighterAttackZone>() : null;
        equipementRouge = parois != null ? combattantRouge.GetComponent<FighterAttackZone>() : null;
        reculEquipement = 0f;
        rapprochementDecor = 0f;
        elevationDecor = 0f;
    }

    // Au départ du plan, anticiper un pilier dans le sens de l'orbite plutôt que monter dessus.
    internal float DegagementOrbite(Vector3 centre, Vector3 axe, float sens)
    {
        float distance = axe.magnitude;
        float rayon = CalculerRayonProtection();
        for (int angle = 0; angle <= 20; angle += 5)
        {
            Vector3 direction = Quaternion.AngleAxis(sens * angle, Vector3.up) * axe.normalized;
            if (MesurerDistanceLibre(centre, direction, distance, rayon) >= distance)
                return angle / 360f;
        }
        return 0f;
    }

    // Empêche la caméra d'entrer dans le décor tout en gardant les combattants visibles dans le cadre.
    internal Vector3 CorrigerPosition(Vector3 cible, Vector3 position, Vector3 piedsBleus, Vector3 piedsRouges,
        float tempsEcoule, RingOutCamera sortie)
    {
        cadrerBleu = sortie == null || !sortie.SortieBleue;
        cadrerRouge = sortie == null || sortie.SortieBleue;
        transitionSortie = sortie?.Transition ?? 0f;
        float rayon = CalculerRayonProtection();
        // Un balayage seul ne suffit pas si son origine chevauche déjà une paroi.
        Vector3 origine = EcarterDuDecor(cible, rayon);
        Vector3 direction = position - cible;
        float distance = direction.magnitude;
        if (distance < 0.0001f) return EcarterDuDecor(position, rayon);
        direction /= distance;

        volumesCombattants[0] = LireVolumeCombattant(piedsBleus, formeBleue);
        volumesCombattants[1] = LireVolumeCombattant(piedsRouges, formeRouge);
        // Viser juste au-dessus du sol distingue les rebords qui cachent les pieds du sol qui les porte.
        pointPiedsBleus = piedsBleus + Vector3.up * 0.15f;
        pointPiedsRouges = piedsRouges + Vector3.up * 0.15f;

        // Lors d'un croisement, le combattant le plus proche peut sortir du cadre même en terrain libre.
        float reculMinimum = DistancePourCadrer(cible, direction);
        if (equipementBleu != null && equipementRouge != null)
        {
            // N'élargir un plan serré que si une extrémité sort réellement du cadre.
            Quaternion inverse = Quaternion.Inverse(Quaternion.LookRotation(-direction, Vector3.up));
            float tangente = Mathf.Tan(cameraVue.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float necessaire = Mathf.Max(cadrerBleu ? ReculExtremite(equipementBleu) : 0f,
                cadrerRouge ? ReculExtremite(equipementRouge) : 0f);
            reculEquipement = Mathf.Max(necessaire, reculEquipement - vitesseRetour * tempsEcoule);
            reculMinimum = Mathf.Max(reculMinimum, reculEquipement);

            float ReculExtremite(FighterAttackZone zone)
            {
                Vector3 p = inverse * (zone.ExtremiteAffichee - cible);
                // La pointe visible dépasse le segment de frappe d'environ quatre centimètres.
                return (Mathf.Max(Mathf.Abs(p.y), Mathf.Abs(p.x) / cameraVue.aspect) + 0.06f) / tangente - p.z;
            }
        }
        if (distance < reculMinimum)
        {
            distance = reculMinimum;
            position = cible + direction * distance;
        }

        Vector3 positionInitialeProtegee = ProtegerPosition(origine, position, rayon);
        bool obstacle = (positionInitialeProtegee - position).sqrMagnitude > 0.000001f;
        if (!obstacle && rapprochementDecor <= 0f && elevationDecor <= 0f && CombattantsVisiblesDepuis(positionInitialeProtegee))
            return positionInitialeProtegee;

        Vector3 horizontal = new Vector3(direction.x, 0f, direction.z).normalized;
        if (horizontal.sqrMagnitude < 0.5f) horizontal = Vector3.back;
        float inclinaison = Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;

        var cadre = new CadreRecherche
        {
            cible = cible,
            origine = origine,
            horizontal = horizontal,
            inclinaison = inclinaison,
            distance = distance,
            rayon = rayon
        };

        bool cadreTrouve = RechercherElevationLibre(in cadre, out Vector3 positionLibre,
            out float reculSouhaite, out float elevationNecessaire);
        if (!cadreTrouve)
        {
            // Une marche sous une cheville peut invalider tous les angles. Garder les corps dans le cadre.
            pointPiedsBleus += Vector3.up * 0.2f;
            pointPiedsRouges += Vector3.up * 0.2f;
            cadreTrouve = RechercherElevationLibre(in cadre, out positionLibre, out reculSouhaite, out elevationNecessaire);
        }
        return AppliquerRetourProgressif(in cadre, positionInitialeProtegee, cadreTrouve,
            positionLibre, reculSouhaite, elevationNecessaire, tempsEcoule);
    }

    // Une sphère englobant le plan proche protège aussi les coins de l'image en 16:9.
    private float CalculerRayonProtection()
    {
        float demiHauteur = cameraVue.nearClipPlane * Mathf.Tan(cameraVue.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float demiLargeur = demiHauteur * cameraVue.aspect;
        return Mathf.Max(rayonProtection, new Vector3(demiLargeur, demiHauteur, cameraVue.nearClipPlane).magnitude);
    }

    // Monte du même côté du combat (sous 90°) : ni inversion des joueurs, ni changement de focale.
    private bool RechercherElevationLibre(in CadreRecherche cadre, out Vector3 positionLibre,
        out float reculSouhaite, out float elevationNecessaire)
    {
        elevationNecessaire = 0f;
        if (EssayerElevation(in cadre, 0f, out positionLibre, out reculSouhaite))
            return true;

        float elevationMax = Mathf.Max(0f, 89f - cadre.inclinaison);
        float bas = 0f;
        for (float haut = Mathf.Min(10f, elevationMax); haut > bas; haut = Mathf.Min(haut + 10f, elevationMax))
        {
            if (!EssayerElevation(in cadre, haut, out positionLibre, out reculSouhaite))
            {
                bas = haut;
                continue;
            }

            // Dichotomie pour retenir le plus petit angle qui dégage les deux combattants.
            for (int i = 0; i < 7; i++)
            {
                float milieu = (bas + haut) * 0.5f;
                if (EssayerElevation(in cadre, milieu, out Vector3 positionMilieu, out float reculMilieu))
                {
                    haut = milieu;
                    positionLibre = positionMilieu;
                    reculSouhaite = reculMilieu;
                }
                else bas = milieu;
            }

            elevationNecessaire = haut;
            return true;
        }
        return false;
    }

    private Vector3 AppliquerRetourProgressif(in CadreRecherche cadre, Vector3 positionInitialeProtegee,
        bool cadreTrouve, Vector3 positionLibre, float reculSouhaite, float elevationNecessaire, float tempsEcoule)
    {
        // Si aucun angle n'est praticable (par exemple sous un plafond), la collision reste prioritaire.
        if (!cadreTrouve)
        {
            elevationDecor = 0f;
            positionLibre = positionInitialeProtegee;
            reculSouhaite = cadre.distance;
        }
        else
        {
            // Après la sortie, redescendre dès que le pilier est dépassé et que le gagnant est visible.
            float vitesse = cadrerBleu && cadrerRouge ? vitesseRetour : vitesseRetour * 2.5f;
            float retourAngulaire = vitesse / Mathf.Max(cadre.distance, 1f) * Mathf.Rad2Deg * tempsEcoule;
            float angleRetour = Mathf.MoveTowards(elevationDecor, elevationNecessaire, retourAngulaire);
            elevationDecor = elevationNecessaire;
            // Sous une corniche, ne retenir l’angle du retour progressif que si la vue reste dégagée.
            if (angleRetour > elevationNecessaire &&
                EssayerElevation(in cadre, angleRetour, out Vector3 positionRetour, out float reculRetour))
            {
                elevationDecor = angleRetour;
                positionLibre = positionRetour;
                reculSouhaite = reculRetour;
            }
        }

        Vector3 direction = (positionLibre - cadre.cible).normalized;
        float distanceLibre = Vector3.Distance(cadre.cible, positionLibre);
        float rapprochementNecessaire = reculSouhaite - distanceLibre;
        // Rapproche immédiatement ; le retour progressif ne doit jamais couper les personnages.
        rapprochementDecor = rapprochementNecessaire >= rapprochementDecor
            ? rapprochementNecessaire
            : Mathf.MoveTowards(rapprochementDecor, rapprochementNecessaire, vitesseRetour * tempsEcoule);

        float distanceAffichee = Mathf.Min(distanceLibre, Mathf.Max(0f, reculSouhaite - rapprochementDecor));
        if (cadreTrouve) distanceAffichee = Mathf.Max(distanceAffichee, DistancePourCadrer(cadre.cible, direction));

        Vector3 resultat = ProtegerPosition(cadre.origine, cadre.cible + direction * distanceAffichee, cadre.rayon);
        if (cadreTrouve && (Vector3.Distance(cadre.cible, resultat) < DistancePourCadrer(cadre.cible, (resultat - cadre.cible).normalized) ||
            !CombattantsVisiblesDepuis(resultat)))
            resultat = positionLibre;

        rapprochementDecor = Mathf.Max(0f, reculSouhaite - Vector3.Distance(cadre.cible, resultat));
        return resultat;
    }

    private bool EssayerElevation(in CadreRecherche cadre, float elevation, out Vector3 libre, out float recul)
    {
        float angle = (cadre.inclinaison + elevation) * Mathf.Deg2Rad;
        Vector3 axe = cadre.horizontal * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
        recul = Mathf.Max(cadre.distance, DistancePourCadrer(cadre.cible, axe) + 0.05f);
        libre = ProtegerPosition(cadre.origine, cadre.cible + axe * recul, cadre.rayon);
        Vector3 trajet = libre - cadre.cible;
        return trajet.magnitude >= DistancePourCadrer(cadre.cible, trajet.normalized) && CombattantsVisiblesDepuis(libre);
    }

    private bool CombattantsVisiblesDepuis(Vector3 point)
    {
        return (!cadrerBleu || VueDegagee(point, volumesCombattants[0].center) && VueDegagee(point, pointPiedsBleus)) &&
            (!cadrerRouge || VueDegagee(point, volumesCombattants[1].center) && VueDegagee(point, pointPiedsRouges));
    }

    private Bounds LireVolumeCombattant(Vector3 pieds, CharacterController forme)
    {
        Bounds volume = forme != null ? forme.bounds : new Bounds(pieds + Vector3.up, new Vector3(1f, 2f, 1f));
        // Pendant l'orbite, resserrer progressivement le plan sur le vainqueur.
        float marge = margeVolume * (1f - transitionSortie);
        Vector3 margeAuSol = new Vector3(marge, 0f, marge);
        volume.SetMinMax(volume.min - margeAuSol, volume.max + Vector3.one * marge);
        return volume;
    }

    private float DistancePourCadrer(Vector3 cible, Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return float.PositiveInfinity;
        Quaternion inverse = Quaternion.Inverse(Quaternion.LookRotation(-direction, Vector3.up));
        // Quatre pour cent de marge sur chaque bord, équipement compris.
        float tangenteY = Mathf.Tan(cameraVue.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.92f;
        float tangenteX = tangenteY * cameraVue.aspect;
        float distance = cameraVue.nearClipPlane;
        for (int joueur = 0; joueur < volumesCombattants.Length; joueur++)
        {
            if (joueur == 0 ? !cadrerBleu : !cadrerRouge) continue;
            Bounds volume = volumesCombattants[joueur];
            for (int i = 0; i < 8; i++)
            {
                Vector3 coin = volume.center + Vector3.Scale(volume.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 local = inverse * (coin - cible);
                // Dans les cages, conserver la portée latérale sans ajouter cette marge au-dessus de la tête.
                float largeur = Mathf.Abs(local.x) + (margeEquipement - margeVolume);
                float distanceCoin = Mathf.Max(largeur / tangenteX, Mathf.Abs(local.y) / tangenteY) - local.z;
                distance = Mathf.Max(distance, Mathf.Max(distanceCoin, cameraVue.nearClipPlane - local.z));
            }
        }
        return distance;
    }

    private bool VueDegagee(Vector3 position, Vector3 point)
    {
        Vector3 trajet = point - position;
        float distance = trajet.magnitude;
        return distance < 0.0001f || MesurerDistanceLibre(position, trajet / distance, distance, 0.08f) >= distance - 0.04f;
    }

    private Vector3 ProtegerPosition(Vector3 origine, Vector3 position, float rayon)
    {
        Vector3 trajet = position - origine;
        float distance = trajet.magnitude;
        if (distance < 0.0001f) return EcarterDuDecor(position, rayon);
        Vector3 direction = trajet / distance;
        float libre = MesurerDistanceLibre(origine, direction, distance, rayon);
        return EcarterDuDecor(libre < distance ? origine + direction * libre : position, rayon);
    }

    private const float MargeCollision = 0.03f;
    private const int PassesEcartement = 4;

    private float MesurerDistanceLibre(Vector3 origine, Vector3 direction, float distance, float rayon)
    {
        if (Physics.SphereCast(origine, rayon, direction, out RaycastHit contact,
            distance, calquesDecor, QueryTriggerInteraction.Ignore))
            return Mathf.Max(0f, contact.distance - MargeCollision);

        return distance;
    }

    private Vector3 EcarterDuDecor(Vector3 position, float rayon)
    {
        Vector3 echelle = transform.lossyScale;
        float echelleMax = Mathf.Max(Mathf.Abs(echelle.x), Mathf.Abs(echelle.y), Mathf.Abs(echelle.z));
        volumeProtection.radius = rayon / Mathf.Max(0.0001f, echelleMax);

        // PhysX exige une forme active pour ComputePenetration. Elle est désactivée avant tout pas physique.
        volumeProtection.enabled = true;
        try
        {
            // Plusieurs passes permettent de sortir d'un coin touchant deux ou trois surfaces.
            for (int passe = 0; passe < PassesEcartement; passe++)
            {
                int nombre;
                while (true)
                {
                    nombre = Physics.OverlapSphereNonAlloc(position, rayon, chevauchementsDecor,
                        calquesDecor, QueryTriggerInteraction.Ignore);
                    if (nombre < chevauchementsDecor.Length) break;
                    System.Array.Resize(ref chevauchementsDecor, chevauchementsDecor.Length * 2);
                }

                bool deplace = false;
                for (int i = 0; i < nombre; i++)
                {
                    Collider obstacle = chevauchementsDecor[i];
                    if (!Physics.ComputePenetration(volumeProtection, position, Quaternion.identity,
                        obstacle, obstacle.transform.position, obstacle.transform.rotation,
                        out Vector3 direction, out float profondeur) || profondeur <= 0f) continue;
                    position += direction * (profondeur + MargeCollision);
                    deplace = true;
                }
                if (!deplace) break;
            }
        }
        finally { volumeProtection.enabled = false; }
        return position;
    }
}
