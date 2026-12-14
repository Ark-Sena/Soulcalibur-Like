using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PanneauResultat : MonoBehaviour
{
    [Header("Résultat du match")]
    [SerializeField] private CatalogueArmures catalogue;
    [SerializeField] private TMP_Text annonce;
    [SerializeField] private TMP_Text variante;
    [SerializeField] private Image pastille;
    [SerializeField] private TMP_Text joueurGagnant;
    [SerializeField] private TMP_Text adversaire;
    [SerializeField] private TMP_Text score;
    [SerializeField] private Image[] pointsGagnant;
    [SerializeField] private Image[] pointsAdversaire;
    [SerializeField] private Button revanche;
    [SerializeField] private TMP_Text libelleRevanche;
    [SerializeField] private TMP_Text titreManches;
    [SerializeField] private VueVersus presentationVersus;

    private bool victoireJ1;

    [Header("Portrait")]
    [SerializeField] private GameObject plateau;
    [SerializeField] private FighterPaletteVisual palette;
    [SerializeField] private Animator modele;
    [SerializeField] private Camera cameraPortrait;
    [SerializeField] private AnimationClip poseBuste;
    [SerializeField, Range(0f, 1f)] private float instantPose = 0.8125f;

    public void Afficher(BattleManager match)
    {
        victoireJ1 = match.VictoiresBleues > match.VictoiresRouges;
        int armure = victoireJ1 ? GameModeSelection.VarianteJoueur1 : GameModeSelection.VarianteJoueur2;
        annonce.text = match.MessageRound;
        CatalogueArmures.Coloris choix = catalogue.Lire(armure);
        variante.text = choix.nom;
        pastille.color = choix.couleurPastille;

        // Le gagnant est toujours à gauche, même pour une victoire de J2.
        int gagnes = victoireJ1 ? match.VictoiresBleues : match.VictoiresRouges;
        int perdus = victoireJ1 ? match.VictoiresRouges : match.VictoiresBleues;
        string rouge = GameModeSelection.ContreIA ? "CPU" : "J2";
        joueurGagnant.text = victoireJ1 ? "J1" : rouge;
        adversaire.text = victoireJ1 ? rouge : "J1";
        score.text = $"{gagnes} - {perdus}";
        InterfaceCombat.ActualiserMarqueurs(pointsGagnant, gagnes);
        InterfaceCombat.ActualiserMarqueurs(pointsAdversaire, perdus);
        if (GameModeSelection.ModeChoisi == GameMode.Arcade) AfficherBilanArcade();

        gameObject.SetActive(true);
        plateau.SetActive(true);
        poseBuste.SampleAnimation(modele.gameObject, poseBuste.length * instantPose);
        palette.AppliquerVariante(armure);
        StartCoroutine(FigerPortrait());

        EventSystem systeme = EventSystem.current;
        if (systeme != null)
        {
            systeme.sendNavigationEvents = true;
            if (revanche != null) systeme.SetSelectedGameObject(revanche.gameObject);
        }
    }

    private IEnumerator FigerPortrait()
    {
        // La pose est fixe. ApercuCombattant conserve l'image jusqu'à la fermeture.
        yield return new WaitForEndOfFrame();
        cameraPortrait.enabled = false;
    }

    private void AfficherBilanArcade()
    {
        titreManches.text = GameModeSelection.TitreStage;
        if (!victoireJ1)
            libelleRevanche.text = "CONTINUER";
        else if (!GameModeSelection.DernierStage)
        {
            string prochain = GameModeSelection.Stages[GameModeSelection.IndexStage + 1].Titre;
            libelleRevanche.text = $"COMBAT SUIVANT ({prochain})";
        }
        else
        {
            annonce.text = "ARCADE TERMINÉ";
            titreManches.text = $"<size=70%>5/5 STAGES</size>\n<size=60%>CONTINUES : {GameModeSelection.Continues}</size>";
            libelleRevanche.text = "REJOUER ARCADE";
        }
    }

    public void Rejouer()
    {
        if (TransitionScene.EnCours) return;
        if (GameModeSelection.ModeChoisi != GameMode.Arcade)
        {
            Choisir(ScenesJeu.Battle);
            return;
        }

        bool pret;
        if (!victoireJ1) pret = GameModeSelection.ContinuerArcade();
        else if (GameModeSelection.DernierStage) pret = GameModeSelection.RejouerArcade();
        else pret = GameModeSelection.StageSuivant();

        if (pret && TransitionScene.Charger(ScenesJeu.Battle, presentationVersus, GameModeSelection.AreneChoisie.NomArene))
            MenuAudio.JouerSon(TypeSonMenu.Valider);
    }

    public void RetourMenuPrincipal() => Choisir(ScenesJeu.MainMenu);

    private static void Choisir(string scene)
    {
        if (!TransitionScene.Charger(scene)) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        MenuAudio.JouerSon(TypeSonMenu.Transition);
    }

    private void OnDisable()
    {
        if (plateau != null) plateau.SetActive(false);
    }
}
