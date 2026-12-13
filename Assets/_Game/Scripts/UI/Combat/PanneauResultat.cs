using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PanneauResultat : MonoBehaviour
{
    [Header("Résultat du Versus")]
    [SerializeField] private TMP_Text annonce;
    [SerializeField] private TMP_Text variante;
    [SerializeField] private Image pastille;
    [SerializeField] private TMP_Text joueurGagnant;
    [SerializeField] private TMP_Text adversaire;
    [SerializeField] private TMP_Text score;
    [SerializeField] private Image[] pointsGagnant;
    [SerializeField] private Image[] pointsAdversaire;
    [SerializeField] private Button revanche;

    [Header("Portrait")]
    [SerializeField] private GameObject plateau;
    [SerializeField] private FighterPaletteVisual palette;
    [SerializeField] private Animator modele;
    [SerializeField] private Camera cameraPortrait;
    [SerializeField] private AnimationClip poseBuste;
    [SerializeField, Range(0f, 1f)] private float instantPose = 0.8125f;

    public void Afficher(BattleManager match)
    {
        bool victoireJ1 = match.VictoiresBleues > match.VictoiresRouges;
        VarianteArmure armure = victoireJ1 ? GameModeSelection.VarianteJoueur1 : GameModeSelection.VarianteJoueur2;
        annonce.text = match.MessageRound;
        variante.text = GameModeSelection.NomVariante(armure);
        pastille.color = GameModeSelection.CouleurPastille(armure);

        // Le gagnant est toujours à gauche, même pour une victoire de J2.
        int gagnes = victoireJ1 ? match.VictoiresBleues : match.VictoiresRouges;
        int perdus = victoireJ1 ? match.VictoiresRouges : match.VictoiresBleues;
        joueurGagnant.text = victoireJ1 ? "J1" : "J2";
        adversaire.text = victoireJ1 ? "J2" : "J1";
        score.text = $"{gagnes} - {perdus}";
        InterfaceCombat.ActualiserMarqueurs(pointsGagnant, gagnes);
        InterfaceCombat.ActualiserMarqueurs(pointsAdversaire, perdus);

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

    public void Rejouer() => Choisir(ScenesJeu.Battle);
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
