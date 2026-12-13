using System.Collections;
using UnityEngine;

// Observateur des appuis et des contacts. Aucun déplacement ni résultat de combat n'est modifié.
[DisallowMultipleComponent]
public sealed class SonsSurface : MonoBehaviour
{
    private const string NomCalqueLimites = "LimitesArene";
    private const string NomRiveEau = "SolSecondaire_4";
    private const int MasqueSolParDefaut = 1 << 0;
    private const int TicksPasCourt = 8;
    private const int TickImpactProjectionB = 65;
    private const int TicksRetombeeMur = 26;
    private const float SeuilVitesseMarcheCarree = 0.0025f;
    private const float HauteurLeveePied = 0.15f;
    private const float HauteurPosePied = 0.14f;
    private const float VolumeGlissade = 0.6f;
    private const float VolumePas = 0.65f;

    [System.Serializable]
    public struct Surface
    {
        public AudioClip pas, pasCourt, courseDroite, chute;
    }

    [System.Serializable]
    public class Terrain
    {
        public Surface principal;
        public string autreSol;
        public Surface secondaire;
        public AudioClip glissade, eau, chocMur, retombeeMur, projectionB;
    }

    private struct Appui
    {
        public Transform pied;
        public bool leve;
    }

    private Terrain terrain;
    private AudioSource source;
    private CharacterController corps;
    private Transform modele;
    private FighterMovement mouvement;
    private FighterCombat combat;
    private FighterReaction reaction;
    private FighterProjection projection;
    private FighterRingOut sortie;
    private Collider rive;
    private Appui droit, gauche;
    private Vector3 piedsPrecedents;
    private bool eauJouee, enCourse, configure;
    private int calqueLimites;
    private int masqueLimites;
    private int ticksDepuisPas = TicksPasCourt;
    private int ticksMur;
    private uint dernierChoc;

    public float Volume
    {
        set
        {
            if (source != null) source.volume = value;
        }
    }

    public void Configurer(Terrain profil, Arena arene)
    {
        if (profil == null || arene == null) return;
        terrain = profil;
        calqueLimites = LayerMask.NameToLayer(NomCalqueLimites);
        masqueLimites = calqueLimites >= 0 ? 1 << calqueLimites : 0;

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        corps = GetComponent<CharacterController>();
        combat = GetComponent<FighterCombat>();
        mouvement = GetComponent<FighterMovement>();
        reaction = GetComponent<FighterReaction>();
        projection = GetComponent<FighterProjection>();
        sortie = GetComponent<FighterRingOut>();
        var rig = GetComponentInChildren<MitsurugiNativeRig>();
        if (corps == null || rig == null)
        {
            enabled = false;
            return;
        }

        modele = rig.transform;
        droit.pied = rig.PiedDroit;
        gauche.pied = rig.PiedGauche;
        if (terrain.eau != null)
        {
            foreach (MeshCollider sol in arene.GetComponentsInChildren<MeshCollider>())
            {
                if (sol.name == NomRiveEau)
                {
                    rive = sol;
                    break;
                }
            }
            piedsPrecedents = Pieds();
        }
        configure = true;
        if (isActiveAndEnabled) StartCoroutine(EcouterAppuis());
    }

    private void OnEnable()
    {
        if (configure) StartCoroutine(EcouterAppuis());
    }

    private void JouerSiPresent(AudioClip clip, float volume = 1f)
    {
        if (source != null && clip != null) source.PlayOneShot(clip, volume);
    }

    private Surface Sous(Vector3 position)
    {
        if (!string.IsNullOrEmpty(terrain.autreSol) &&
            Physics.Raycast(position + Vector3.up * 0.3f, Vector3.down, out var hit, 1f,
                MasqueSolParDefaut, QueryTriggerInteraction.Ignore)
            && hit.collider.name == terrain.autreSol)
            return terrain.secondaire;
        return terrain.principal;
    }

    private Vector3 Pieds() => corps.bounds.center - Vector3.up * corps.bounds.extents.y;

    public void JouerChute()
    {
        if (isActiveAndEnabled && configure && (sortie == null || !sortie.EstSortiDuRing) && corps.isGrounded)
            JouerSiPresent(Sous(Pieds()).chute);
    }

    private IEnumerator EcouterAppuis()
    {
        // Lire la pose après l'Animator à 50 Hz, avant l'interpolation d'affichage.
        var attente = new WaitForFixedUpdate();
        while (true)
        {
            yield return attente;
            if (terrain.projectionB != null && projection != null &&
                projection.EtatAnimator == EtatProjection.ProjectionB && projection.Tick == TickImpactProjectionB)
                JouerSiPresent(terrain.projectionB);

            ticksDepuisPas++;
            bool libre = mouvement != null && mouvement.isActiveAndEnabled &&
                (reaction == null || reaction.PeutAgir) &&
                (combat == null || !combat.Occupe) &&
                (sortie == null || !sortie.EstSortiDuRing);
            bool marche = libre && mouvement.VitesseAnimation.sqrMagnitude >= SeuilVitesseMarcheCarree;
            bool course = marche && mouvement.PasActuel == PasCombat.CourseAvant;
            if (enCourse && libre && !course && corps.isGrounded)
                JouerSiPresent(terrain.glissade, VolumeGlissade);
            enCourse = course;
            if (!marche)
            {
                droit.leve = gauche.leve = false;
                continue;
            }

            Ecouter(ref droit, true);
            Ecouter(ref gauche, false);
        }
    }

    private void Ecouter(ref Appui appui, bool coteDroit)
    {
        if (appui.pied == null || modele == null) return;
        // Hystérésis autour de la hauteur de repos de la cheville de Mitsurugi (13 cm).
        float hauteur = appui.pied.position.y - modele.position.y;
        if (hauteur > HauteurLeveePied) appui.leve = true;
        if (!appui.leve || hauteur > HauteurPosePied) return;
        appui.leve = false;

        Surface sol = Sous(appui.pied.position);
        AudioClip pas = ticksDepuisPas < TicksPasCourt ? sol.pasCourt : sol.pas;
        if (enCourse) pas = coteDroit ? sol.courseDroite : sol.pasCourt;
        JouerSiPresent(pas, VolumePas);
        ticksDepuisPas = 0;
    }

    private void FixedUpdate()
    {
        if (!configure) return;
        if (ticksMur > 0 && --ticksMur == 0 && (sortie == null || !sortie.EstSortiDuRing) &&
            reaction != null && dernierChoc == reaction.NumeroImpact)
            JouerSiPresent(terrain.retombeeMur);
        if (rive == null) return;

        // Le passage dans l'eau peut précéder ou suivre le Ring Out.
        Vector3 pieds = Pieds();
        Vector3 trajet = pieds - piedsPrecedents;
        bool franchissement = (sortie != null && sortie.EstSortiDuRing) ||
            (masqueLimites != 0 && (corps.excludeLayers.value & masqueLimites) != 0);
        if (!franchissement) eauJouee = false;
        else if (!eauJouee && trajet.y < -0.0001f && rive.Raycast(new Ray(piedsPrecedents, trajet), out _, trajet.magnitude))
            EntrerDansEau();
        piedsPrecedents = pieds;
    }

    private void EntrerDansEau()
    {
        JouerSiPresent(terrain.eau);
        eauJouee = true;
    }

    private void OnControllerColliderHit(ControllerColliderHit contact)
    {
        if (!isActiveAndEnabled || !configure || terrain == null) return;
        // À Lakeside la capsule s'arrête à sa marge de contact sans traverser le plan.
        if (!eauJouee && contact.collider == rive && sortie != null && sortie.EstSortiDuRing)
            EntrerDansEau();

        // Choc du 4K mesuré dans les deux cages et à Eurydice. Pas de rebond physique.
        if (terrain.chocMur == null || reaction == null || !reaction.EnChute ||
            reaction.ActionImpact != CombatAction.PiedArriere || reaction.NumeroImpact == dernierChoc ||
            contact.collider is not MeshCollider ||
            (calqueLimites >= 0 && contact.gameObject.layer == calqueLimites) ||
            Mathf.Abs(contact.normal.y) > 0.5f || Vector3.Dot(contact.moveDirection, contact.normal) > -0.5f) return;

        dernierChoc = reaction.NumeroImpact;
        JouerSiPresent(terrain.chocMur);
        ticksMur = TicksRetombeeMur;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (source != null) source.Stop();
    }
}
