using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// Affiche en mode Training l'historique d'entrées et la fiche technique du dernier coup/événement.
[DisallowMultipleComponent]
public sealed class TelemetriePracticeUI : MonoBehaviour
{
    private const int TailleHistorique = 10;
    private const int DirectionNeutre = 5;
    private const int CapaciteTamponTexte = 160;

    [Header("Combattants observés")]
    [SerializeField] private FighterCombat joueur;
    [SerializeField] private FighterHealth mannequin;

    [Header("Zones d'affichage")]
    [SerializeField] private GameObject conteneurPractice;
    [SerializeField] private TMP_Text texteHistorique;
    [SerializeField] private TMP_Text texteTechnique;
    [SerializeField] private TMP_Text texteRappelPause;

    private FighterInput entreeJoueur;
    private FighterMovement mouvementJoueur;
    private FighterProjection projectionJoueur;
    private FighterGroundRecovery solJoueur;
    private FighterReaction reactionJoueur;

    private FighterImpactResolver impactsMannequin;
    private FighterReaction reactionMannequin;
    private FighterGuard gardeMannequin;

    private readonly List<string> historiqueEntrees = new(TailleHistorique);
    private readonly StringBuilder constructeur = new(CapaciteTamponTexte);

    private int derniereDirection = DirectionNeutre;
    private int frameActivation = -1;
    private uint derniereAttaque;
    private uint dernierImpactJoueur;
    private EtatProjection dernierEtatProjection;
    private bool dernierUkemi;
    private int vieMannequinPrecedente;
    private string dernierEvenement = "Prêt";
    private string derniereFicheCoup = "Frappez pour voir la hauteur et les dégâts";

    private void OnEnable()
    {
        bool training = GameModeSelection.ModeChoisi == GameMode.Training;
        if (conteneurPractice != null)
            conteneurPractice.SetActive(training);

        if (!training || joueur == null)
        {
            enabled = false;
            return;
        }

        entreeJoueur = joueur.GetComponent<FighterInput>();
        mouvementJoueur = joueur.GetComponent<FighterMovement>();
        projectionJoueur = joueur.GetComponent<FighterProjection>();
        solJoueur = joueur.GetComponent<FighterGroundRecovery>();
        reactionJoueur = joueur.GetComponent<FighterReaction>();

        if (mannequin != null)
        {
            impactsMannequin = mannequin.GetComponent<FighterImpactResolver>();
            reactionMannequin = mannequin.GetComponent<FighterReaction>();
            gardeMannequin = mannequin.GetComponent<FighterGuard>();
            vieMannequinPrecedente = mannequin.PointsVie;

            if (impactsMannequin != null)
            {
                impactsMannequin.DegatsRecus += SurToucheMannequin;
                impactsMannequin.CoupBloque += SurBlocageMannequin;
            }
            mannequin.VieModifiee += SurVieMannequinModifiee;
        }

        frameActivation = Time.frameCount;
        if (texteRappelPause != null)
        {
            ListeCoups liste = FindAnyObjectByType<ListeCoups>(FindObjectsInactive.Include);
            int total = liste != null ? liste.NombreTotalCoups : 0;
            string detailCoups = total > 0 ? $"Liste des coups ({total} techniques)" : "Liste des coups";
            texteRappelPause.text = $"Start / Échap : Pause - {detailCoups} - Commandes - Mannequin";
        }

        ActualiserAffichage();
    }

    private void OnDisable()
    {
        if (impactsMannequin != null)
        {
            impactsMannequin.DegatsRecus -= SurToucheMannequin;
            impactsMannequin.CoupBloque -= SurBlocageMannequin;
        }
        if (mannequin != null)
            mannequin.VieModifiee -= SurVieMannequinModifiee;
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || joueur == null) return;

        bool modifie = false;
        modifie |= ObserverEntrees();
        modifie |= ObserverAttaqueEtEtats();

        if (modifie)
            ActualiserAffichage();
    }

    private bool ObserverEntrees()
    {
        if (Time.frameCount == frameActivation || entreeJoueur == null || !entreeJoueur.isActiveAndEnabled) return false;

        int direction = LireDirectionPave();
        bool directionChangee = direction != derniereDirection;
        derniereDirection = direction;

        TouchesCombat appuis = entreeJoueur.LireBoutonsAppuyes();
        if (appuis == TouchesCombat.Aucune && (!directionChangee || direction == DirectionNeutre)) return false;

        if (entreeJoueur.Guard)
            appuis |= TouchesCombat.G;

        constructeur.Clear();
        constructeur.Append(SymboleDirection(direction));
        AjouterGlypheBouton(appuis, TouchesCombat.A, '\u24B6');
        AjouterGlypheBouton(appuis, TouchesCombat.B, '\u24B7');
        AjouterGlypheBouton(appuis, TouchesCombat.K, '\u24C0');
        AjouterGlypheBouton(appuis, TouchesCombat.G, '\u24BC');
        AjouterEntree(constructeur.ToString());
        return true;
    }

    private bool ObserverAttaqueEtEtats()
    {
        bool modifie = false;

        if (joueur.AttaqueEnCours && joueur.NumeroAttaque != derniereAttaque)
        {
            derniereAttaque = joueur.NumeroAttaque;
            CombatAction action = joueur.DeuxiemeHorizontale ? CombatAction.HorizontaleSuite : joueur.AttaqueActuelle;
            FighterAttackProfile.Attaque coup = joueur.LireAttaque(action);
            string nom = FormaterNomAction(action);
            string hauteur = LibelleHauteur(coup.hauteur, coup.imparable);
            derniereFicheCoup = $"{nom}\n{hauteur}  -  {coup.degats} PV";
            modifie = true;
        }

        if (reactionJoueur != null && reactionJoueur.NumeroImpact != dernierImpactJoueur)
        {
            dernierImpactJoueur = reactionJoueur.NumeroImpact;
            if (reactionJoueur.ActionImpact == CombatAction.FrappeDeviee)
            {
                dernierEvenement = "DÉVIATION";
                modifie = true;
            }
        }

        if (projectionJoueur != null && projectionJoueur.EtatAnimator != dernierEtatProjection)
        {
            dernierEtatProjection = projectionJoueur.EtatAnimator;
            if (dernierEtatProjection is EtatProjection.DechoppeA or EtatProjection.DechoppeB)
            {
                dernierEvenement = "DÉCHOPPE";
                modifie = true;
            }
            else if (dernierEtatProjection == EtatProjection.RiposteFalsePurification)
            {
                dernierEvenement = "PARADE - FALSE PURIFICATION";
                modifie = true;
            }
            else if (dernierEtatProjection is EtatProjection.ProjectionA or EtatProjection.ProjectionB)
            {
                dernierEvenement = "PROJECTION";
                modifie = true;
            }
        }

        if (solJoueur != null && solJoueur.EnUkemi != dernierUkemi)
        {
            dernierUkemi = solJoueur.EnUkemi;
            if (dernierUkemi)
            {
                dernierEvenement = "UKEMI";
                modifie = true;
            }
        }

        return modifie;
    }

    private void SurVieMannequinModifiee()
    {
        if (mannequin == null || mannequin.PointsVie <= vieMannequinPrecedente) return;
        vieMannequinPrecedente = mannequin.PointsVie;
        ActualiserAffichage();
    }

    private void SurToucheMannequin()
    {
        if (mannequin == null) return;
        int degats = Mathf.Max(0, vieMannequinPrecedente - mannequin.PointsVie);
        vieMannequinPrecedente = mannequin.PointsVie;
        string detail = reactionMannequin != null && reactionMannequin.EnChute ? "TOUCHE AÉRIENNE" : "TOUCHE";
        dernierEvenement = degats > 0 ? $"{detail} (-{degats} PV)" : detail;
        ActualiserAffichage();
    }

    private void SurBlocageMannequin()
    {
        bool basse = gardeMannequin != null && gardeMannequin.Posture == PostureGarde.Basse;
        dernierEvenement = basse ? "GARDE BASSE" : "GARDE HAUTE";
        ActualiserAffichage();
    }

    private void AjouterEntree(string jeton)
    {
        if (historiqueEntrees.Count >= TailleHistorique)
            historiqueEntrees.RemoveAt(0);
        historiqueEntrees.Add(jeton);
    }

    private void ActualiserAffichage()
    {
        if (texteHistorique != null)
        {
            constructeur.Clear();
            constructeur.Append("Entrées : ");
            for (int i = 0; i < historiqueEntrees.Count; i++)
            {
                if (i > 0) constructeur.Append("  ");
                constructeur.Append(historiqueEntrees[i]);
            }
            texteHistorique.text = constructeur.ToString();
        }

        if (texteTechnique != null)
        {
            string posture = joueur != null && joueur.Posture != PostureArme.Normale
                ? $"  <nobr>-  Posture : {LibellePosture(joueur.Posture)}</nobr>"
                : string.Empty;
            string vie = mannequin != null
                ? $"  <nobr>-  Cible : {mannequin.PointsVie}/{mannequin.PointsVieMaximum} PV</nobr>"
                : string.Empty;
            texteTechnique.text = $"{derniereFicheCoup}\n<size=85%>{dernierEvenement}{posture}{vie}</size>";
        }
    }

    private int LireDirectionPave()
    {
        Vector2 dep = entreeJoueur.Deplacement;
        bool arriere = mouvementJoueur != null && mouvementJoueur.EstVersArriere(dep.x);
        int x = dep.x == 0f ? 0 : (arriere ? -1 : 1);
        int y = dep.y == 0f ? 0 : (dep.y > 0f ? 1 : -1);
        return 5 + x + 3 * y;
    }

    private static string SymboleDirection(int dir) => dir switch
    {
        1 => "↙",
        2 => "↓",
        3 => "↘",
        4 => "←",
        6 => "→",
        7 => "↖",
        8 => "↑",
        9 => "↗",
        _ => ""
    };

    private void AjouterGlypheBouton(TouchesCombat appuis, TouchesCombat bouton, char glyphe)
    {
        if ((appuis & bouton) == 0) return;
        if (constructeur.Length > 0) constructeur.Append('+');
        constructeur.Append(glyphe);
    }

    private static string LibelleHauteur(AttackHeight hauteur, bool imparable)
    {
        string baseHauteur = hauteur switch
        {
            AttackHeight.High => "<color=#D53CFF>\u24BD HAUT</color>",
            AttackHeight.Mid => "<color=#FFE445>\u24C2 MOYEN</color>",
            AttackHeight.Low => "<color=#6FBCFF>\u24C1 BAS</color>",
            _ => "<color=#FFFFFF>SPÉCIAL</color>"
        };
        return imparable ? $"{baseHauteur} <color=#FF5533>[IMPARABLE]</color>" : baseHauteur;
    }

    private static string LibellePosture(PostureArme posture) => posture switch
    {
        PostureArme.Relic => "Relic",
        PostureArme.Mist => "Mist",
        PostureArme.HalfMoonDeath => "Half Moon Death",
        PostureArme.FullMoonDeath => "Full Moon Death",
        _ => "Normale"
    };

    private static string FormaterNomAction(CombatAction action)
    {
        string brut = action.ToString();
        var sb = new StringBuilder(brut.Length + 6);
        for (int i = 0; i < brut.Length; i++)
        {
            char c = brut[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(brut[i - 1]))
                sb.Append(' ');
            sb.Append(c);
        }
        return sb.ToString();
    }
}
