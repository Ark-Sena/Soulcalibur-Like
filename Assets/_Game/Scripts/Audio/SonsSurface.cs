using System.Collections;
using UnityEngine;

// Observateur des appuis et des contacts. Aucun déplacement ni résultat de combat n'est modifié.
[DisallowMultipleComponent]
public sealed class SonsSurface : MonoBehaviour
{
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
    private bool eauJouee, enCourse;
    private int ticksDepuisPas = 8;
    private int ticksMur;
    private uint dernierChoc;

    public float Volume { set => source.volume = value; }

    public void Configurer(Terrain profil, Arena arene)
    {
        terrain = profil;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        corps = GetComponent<CharacterController>();
        combat = GetComponent<FighterCombat>();
        mouvement = GetComponent<FighterMovement>();
        reaction = GetComponent<FighterReaction>();
        projection = GetComponent<FighterProjection>();
        sortie = GetComponent<FighterRingOut>();
        var rig = GetComponentInChildren<MitsurugiNativeRig>();
        modele = rig.transform;
        droit.pied = rig.PiedDroit;
        gauche.pied = rig.PiedGauche;
        if (terrain.eau != null)
        {
            foreach (MeshCollider sol in arene.GetComponentsInChildren<MeshCollider>())
                if (sol.name == "SolSecondaire_4") rive = sol;
            piedsPrecedents = Pieds();
        }
        StartCoroutine(EcouterAppuis());
    }

    private Surface Sous(Vector3 position)
    {
        if (!string.IsNullOrEmpty(terrain.autreSol) &&
            Physics.Raycast(position + Vector3.up * 0.3f, Vector3.down, out var hit, 1f, 1, QueryTriggerInteraction.Ignore)
            && hit.collider.name == terrain.autreSol)
            return terrain.secondaire;
        return terrain.principal;
    }

    private Vector3 Pieds() => corps.bounds.center - Vector3.up * corps.bounds.extents.y;

    public void JouerChute()
    {
        if (isActiveAndEnabled && !sortie.EstSortiDuRing && corps.isGrounded)
            source.PlayOneShot(Sous(Pieds()).chute);
    }

    private IEnumerator EcouterAppuis()
    {
        // Lire la pose après l'Animator à 50 Hz, avant l'interpolation d'affichage.
        var attente = new WaitForFixedUpdate();
        while (true)
        {
            yield return attente;
            if (terrain.projectionB != null && projection.EtatAnimator == EtatProjection.ProjectionB && projection.Tick == 65)
                source.PlayOneShot(terrain.projectionB);

            ticksDepuisPas++;
            bool libre = mouvement.isActiveAndEnabled && reaction.PeutAgir && !combat.Occupe && !sortie.EstSortiDuRing;
            bool marche = libre && mouvement.VitesseAnimation.sqrMagnitude >= 0.0025f;
            bool course = marche && mouvement.PasActuel == PasCombat.CourseAvant;
            if (enCourse && libre && !course && corps.isGrounded)
                source.PlayOneShot(terrain.glissade, 0.6f);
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
        // Hystérésis autour de la hauteur de repos de la cheville de Mitsurugi (13 cm).
        float hauteur = appui.pied.position.y - modele.position.y;
        if (hauteur > 0.15f) appui.leve = true;
        if (!appui.leve || hauteur > 0.14f) return;
        appui.leve = false;

        Surface sol = Sous(appui.pied.position);
        AudioClip pas = ticksDepuisPas < 8 ? sol.pasCourt : sol.pas;
        if (enCourse) pas = coteDroit ? sol.courseDroite : sol.pasCourt;
        source.PlayOneShot(pas, 0.65f);
        ticksDepuisPas = 0;
    }

    private void FixedUpdate()
    {
        if (ticksMur > 0 && --ticksMur == 0 && !sortie.EstSortiDuRing && dernierChoc == reaction.NumeroImpact)
            source.PlayOneShot(terrain.retombeeMur);
        if (rive == null) return;

        // Le passage dans l'eau peut précéder ou suivre le Ring Out.
        Vector3 pieds = Pieds();
        Vector3 trajet = pieds - piedsPrecedents;
        bool franchissement = sortie.EstSortiDuRing || (corps.excludeLayers.value & (1 << 8)) != 0;
        if (!franchissement) eauJouee = false;
        else if (!eauJouee && trajet.y < -0.0001f && rive.Raycast(new Ray(piedsPrecedents, trajet), out _, trajet.magnitude))
            EntrerDansEau();
        piedsPrecedents = pieds;
    }

    private void EntrerDansEau()
    {
        source.PlayOneShot(terrain.eau);
        eauJouee = true;
    }

    private void OnControllerColliderHit(ControllerColliderHit contact)
    {
        if (!isActiveAndEnabled || terrain == null) return;
        // À Lakeside la capsule s'arrête à sa marge de contact sans traverser le plan.
        if (!eauJouee && contact.collider == rive && sortie.EstSortiDuRing)
            EntrerDansEau();

        // Choc du 4K mesuré dans les deux cages et à Eurydice. Pas de rebond physique.
        if (terrain.chocMur == null || !reaction.EnChute ||
            reaction.ActionImpact != CombatAction.PiedArriere || reaction.NumeroImpact == dernierChoc ||
            contact.collider is not MeshCollider || contact.gameObject.layer == 8 ||
            Mathf.Abs(contact.normal.y) > 0.5f || Vector3.Dot(contact.moveDirection, contact.normal) > -0.5f) return;

        dernierChoc = reaction.NumeroImpact;
        source.PlayOneShot(terrain.chocMur);
        ticksMur = 26;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (source != null) source.Stop();
    }
}
