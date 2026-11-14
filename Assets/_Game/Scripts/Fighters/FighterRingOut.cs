using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(FighterMovement), typeof(FighterHealth))]
public class FighterRingOut : MonoBehaviour
{
    [SerializeField] private RingArena ring;
    [Header("Chute provisoire")]
    [SerializeField, Min(0.1f)] private float graviteChute = 18f;
    [SerializeField, Min(1f)] private float profondeurChute = 6f;

    private FighterMovement deplacement;
    private FighterCombat combat;
    private FighterHealth sante;
    private float vitesseChute;

    public bool EstSortiDuRing { get; private set; }
    public event Action SortieDuRing;

    private void Awake()
    {
        deplacement = GetComponent<FighterMovement>();
        combat = GetComponent<FighterCombat>();
        sante = GetComponent<FighterHealth>();
    }

    private bool PeutEtreEjecte => isActiveAndEnabled && ring != null && ring.RingOutActifs &&
        sante != null && sante.EstVivant && combat != null && combat.isActiveAndEnabled && Time.timeScale > 0f;

    public Vector3 LimiterDeplacement(Vector3 position, bool autoriseEjection = false)
    {
        if (!isActiveAndEnabled || ring == null || !ring.isActiveAndEnabled || EstSortiDuRing) return position;
        // Un coup autorisé doit franchir le bord réel ; sinon la capsule reste dans la zone sûre.
        return autoriseEjection && PeutEtreEjecte && !ring.Contient(position)
            ? position
            : ring.LimiterPosition(position);
    }

    public void VerifierEjection(bool autoriseEjection)
    {
        // L'autorisation est liée à cet impact, jamais mémorisée pour un déplacement ultérieur.
        if (!autoriseEjection || EstSortiDuRing || !PeutEtreEjecte || ring.Contient(transform.position)) return;
        EstSortiDuRing = true;
        vitesseChute = 0f;
        SortieDuRing?.Invoke();
    }

    private void LateUpdate()
    {
        if (ring == null || deplacement == null || Time.timeScale == 0f) return;
        if (EstSortiDuRing)
        {
            vitesseChute += Mathf.Max(0.1f, graviteChute) * Time.deltaTime;
            deplacement.AppliquerChute(vitesseChute * Time.deltaTime, ring.HauteurSol - Mathf.Max(1f, profondeurChute));
        }
        else if (deplacement.isActiveAndEnabled && !ring.Contient(transform.position))
        {
            // Une position extérieure sans impact autorisé est corrigée, sans défaite.
            deplacement.RamenerDansRing();
        }
    }

    public void Reinitialiser()
    {
        EstSortiDuRing = false;
        vitesseChute = 0f;
    }

    private void OnDisable() => Reinitialiser();
}
