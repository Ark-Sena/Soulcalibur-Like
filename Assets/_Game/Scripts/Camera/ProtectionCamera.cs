using UnityEngine;

// BattleCamera appelle cette protection après avoir interpolé le suivi des combattants.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class ProtectionCamera : MonoBehaviour
{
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
    private Collider[] chevauchementsDecor = new Collider[16];
    private int calquesDecor;
    private float rapprochementDecor;
    private float elevationDecor;

    internal bool EstConfiguree => volumeProtection != null;

    internal void Reinitialiser(Camera vue, Transform combattantBleu, Transform combattantRouge, int calquesSol)
    {
        cameraVue = vue;
        calquesDecor = calquesSol & Physics.DefaultRaycastLayers;
        formeBleue = combattantBleu.GetComponent<CharacterController>();
        formeRouge = combattantRouge.GetComponent<CharacterController>();
        rapprochementDecor = 0f;
        elevationDecor = 0f;
    }

    internal Vector3 CorrigerPosition(Vector3 cible, Vector3 position, Vector3 piedsBleus, Vector3 piedsRouges, float tempsEcoule)
    {
        // Une sphère englobant le plan proche protège aussi les coins de l'image en 16:9.
        float demiHauteur = cameraVue.nearClipPlane * Mathf.Tan(cameraVue.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float demiLargeur = demiHauteur * cameraVue.aspect;
        float rayon = Mathf.Max(rayonProtection,
            new Vector3(demiLargeur, demiHauteur, cameraVue.nearClipPlane).magnitude);
        // Un balayage seul ne suffit pas si son origine chevauche déjà une paroi.
        Vector3 origine = EcarterDuDecor(cible, rayon);
        Vector3 direction = position - cible;
        float distance = direction.magnitude;
        if (distance < 0.0001f) return EcarterDuDecor(position, rayon);
        direction /= distance;

        // Lors d'un croisement, le combattant le plus proche peut sortir du cadre même en terrain libre.
        volumesCombattants[0] = LireVolumeCombattant(piedsBleus, formeBleue);
        volumesCombattants[1] = LireVolumeCombattant(piedsRouges, formeRouge);
        // Viser juste au-dessus du sol distingue les rebords qui cachent les pieds du sol qui les porte.
        piedsBleus += Vector3.up * 0.15f;
        piedsRouges += Vector3.up * 0.15f;
        bool CombattantsVisiblesDepuis(Vector3 point)
        {
            return VueDegagee(point, volumesCombattants[0].center) && VueDegagee(point, piedsBleus) &&
                VueDegagee(point, volumesCombattants[1].center) && VueDegagee(point, piedsRouges);
        }

        float reculMinimum = DistancePourCadrer(cible, direction);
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
        // Tout contre un mur, il faut parfois dépasser 85° pour conserver le recul.
        // Reste sous 90° pour garder le même côté et un axe horizontal défini.
        float elevationMax = Mathf.Max(0f, 89f - inclinaison);
        float elevationNecessaire = 0f;

        bool EssayerElevation(float elevation, out Vector3 libre, out float recul)
        {
            float angle = (inclinaison + elevation) * Mathf.Deg2Rad;
            Vector3 axe = horizontal * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
            recul = Mathf.Max(distance, DistancePourCadrer(cible, axe) + 0.05f);
            libre = ProtegerPosition(origine, cible + axe * recul, rayon);
            Vector3 trajet = libre - cible;
            return trajet.magnitude >= DistancePourCadrer(cible, trajet.normalized) && CombattantsVisiblesDepuis(libre);
        }

        bool cadreTrouve = EssayerElevation(0f, out Vector3 positionLibre, out float reculSouhaite);
        // Monte du même côté du combat : ni inversion des joueurs, ni changement de focale.
        if (!cadreTrouve)
        {
            float bas = 0f;
            for (float haut = Mathf.Min(10f, elevationMax); haut > bas; haut = Mathf.Min(haut + 10f, elevationMax))
            {
                if (!EssayerElevation(haut, out positionLibre, out reculSouhaite))
                {
                    bas = haut;
                    continue;
                }

                // Conserve la position et le recul du plus petit angle déjà validé.
                for (int i = 0; i < 7; i++)
                {
                    float milieu = (bas + haut) * 0.5f;
                    if (EssayerElevation(milieu, out Vector3 positionMilieu, out float reculMilieu))
                    {
                        haut = milieu;
                        positionLibre = positionMilieu;
                        reculSouhaite = reculMilieu;
                    }
                    else bas = milieu;
                }
                elevationNecessaire = haut;
                cadreTrouve = true;
                break;
            }
        }

        // Si aucun angle n'est praticable (par exemple sous un plafond), la collision reste prioritaire.
        if (!cadreTrouve)
        {
            elevationDecor = 0f;
            positionLibre = positionInitialeProtegee;
            reculSouhaite = distance;
        }
        else
        {
            float retourAngulaire = vitesseRetour / Mathf.Max(distance, 1f) * Mathf.Rad2Deg * tempsEcoule;
            float angleRetour = Mathf.MoveTowards(elevationDecor, elevationNecessaire, retourAngulaire);
            elevationDecor = elevationNecessaire;
            // Sous une corniche, ne retenir l’angle du retour progressif que si la vue reste dégagée.
            if (angleRetour > elevationNecessaire &&
                EssayerElevation(angleRetour, out Vector3 positionRetour, out float reculRetour))
            {
                elevationDecor = angleRetour;
                positionLibre = positionRetour;
                reculSouhaite = reculRetour;
            }
        }

        direction = (positionLibre - cible).normalized;
        float distanceLibre = Vector3.Distance(cible, positionLibre);
        float rapprochementNecessaire = reculSouhaite - distanceLibre;
        // Rapproche immédiatement ; le retour progressif ne doit jamais couper les personnages.
        rapprochementDecor = rapprochementNecessaire >= rapprochementDecor
            ? rapprochementNecessaire
            : Mathf.MoveTowards(rapprochementDecor, rapprochementNecessaire, vitesseRetour * tempsEcoule);
        float distanceAffichee = Mathf.Min(distanceLibre, Mathf.Max(0f, reculSouhaite - rapprochementDecor));
        if (cadreTrouve) distanceAffichee = Mathf.Max(distanceAffichee, DistancePourCadrer(cible, direction));
        Vector3 resultat = ProtegerPosition(origine, cible + direction * distanceAffichee, rayon);
        if (cadreTrouve && (Vector3.Distance(cible, resultat) < DistancePourCadrer(cible, (resultat - cible).normalized) ||
            !CombattantsVisiblesDepuis(resultat)))
            resultat = positionLibre;
        rapprochementDecor = Mathf.Max(0f, reculSouhaite - Vector3.Distance(cible, resultat));
        return resultat;
    }

    private Bounds LireVolumeCombattant(Vector3 pieds, CharacterController forme)
    {
        Bounds volume = forme != null ? forme.bounds : new Bounds(pieds + Vector3.up, new Vector3(1f, 2f, 1f));
        // Une marge fixe garde de la place pour le katana pendant toute la frappe.
        Vector3 margeAuSol = new Vector3(margeEquipement, 0f, margeEquipement);
        volume.SetMinMax(volume.min - margeAuSol, volume.max + Vector3.one * margeEquipement);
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
        foreach (Bounds volume in volumesCombattants)
            for (int i = 0; i < 8; i++)
            {
                Vector3 coin = volume.center + Vector3.Scale(volume.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 local = inverse * (coin - cible);
                float distanceCoin = Mathf.Max(Mathf.Abs(local.x) / tangenteX, Mathf.Abs(local.y) / tangenteY) - local.z;
                distance = Mathf.Max(distance, Mathf.Max(distanceCoin, cameraVue.nearClipPlane - local.z));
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

    private float MesurerDistanceLibre(Vector3 origine, Vector3 direction, float distance, float rayon)
    {
        if (Physics.SphereCast(origine, rayon, direction, out RaycastHit contact,
            distance, calquesDecor, QueryTriggerInteraction.Ignore))
            return Mathf.Max(0f, contact.distance - 0.03f);

        return distance;
    }

    private Vector3 EcarterDuDecor(Vector3 position, float rayon)
    {
        // Plusieurs passes permettent de sortir d'un coin touchant deux ou trois surfaces.
        for (int passe = 0; passe < 4; passe++)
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
                Vector3 echelle = transform.lossyScale;
                float echelleMax = Mathf.Max(Mathf.Abs(echelle.x), Mathf.Abs(echelle.y), Mathf.Abs(echelle.z));
                volumeProtection.radius = rayon / Mathf.Max(0.0001f, echelleMax);
                // PhysX exige une forme active pour ce calcul. Elle est désactivée avant tout pas physique.
                volumeProtection.enabled = true;
                try
                {
                    if (!Physics.ComputePenetration(volumeProtection, position, Quaternion.identity,
                        obstacle, obstacle.transform.position, obstacle.transform.rotation,
                        out Vector3 direction, out float profondeur) || profondeur <= 0f) continue;
                    position += direction * (profondeur + 0.03f);
                    deplace = true;
                }
                finally { volumeProtection.enabled = false; }
            }
            if (!deplace) break;
        }
        return position;
    }
}
