using System.Collections;
using TMPro;
using UnityEngine;

public sealed class VueVersus : MonoBehaviour
{
    private const float FractionDepartBandeaux = 0.65f;
    private const float DureeFonduBandeaux = 0.24f;

    [SerializeField] private TMP_Text varianteJoueur1;
    [SerializeField] private TMP_Text varianteJoueur2;
    [SerializeField] private TMP_Text arene;
    [SerializeField] private RectTransform portraitJoueur1;
    [SerializeField] private RectTransform portraitJoueur2;
    [SerializeField] private CanvasGroup bandeauJoueur1;
    [SerializeField] private CanvasGroup bandeauJoueur2;
    [SerializeField] private TMP_Text roleJoueur2;
    [SerializeField] private GameObject plateau;
    [SerializeField] private Animator modeleJoueur1;
    [SerializeField] private Animator modeleJoueur2;
    [SerializeField] private AnimationClip poseBuste;
    [SerializeField, Range(0f, 1f)] private float instantPose = 0.8125f;
    [SerializeField, Min(0f)] private float delaiEntree = 0.11f;
    [SerializeField, Min(0.05f)] private float dureeEntree = 0.47f;

    public void Afficher(string nomArene)
    {
        varianteJoueur1.text = GameModeSelection.NomVariante(GameModeSelection.VarianteJoueur1);
        varianteJoueur2.text = GameModeSelection.NomVariante(GameModeSelection.VarianteJoueur2);
        roleJoueur2.text = GameModeSelection.ModeChoisi == GameMode.Training ? "MANNEQUIN" : "JOUEUR 2";
        arene.text = (nomArene ?? string.Empty).ToUpperInvariant();

        // Les caméras d'aperçu travaillent en unités de scène, hors du Canvas mis à l'échelle.
        plateau.transform.SetParent(null, false);
        plateau.SetActive(true);
        // Les deux modèles de présentation gardent la même pose pendant le glissement.
        float temps = poseBuste.length * instantPose;
        poseBuste.SampleAnimation(modeleJoueur1.gameObject, temps);
        poseBuste.SampleAnimation(modeleJoueur2.gameObject, temps);
        StartCoroutine(EntreeDuoUI.Glisser(portraitJoueur1, portraitJoueur2, delaiEntree, dureeEntree));
        StartCoroutine(AfficherBandeaux());
    }

    private IEnumerator AfficherBandeaux()
    {
        // Les noms apparaissent pendant la décélération des portraits.
        double debut = Time.unscaledTimeAsDouble + delaiEntree + dureeEntree * FractionDepartBandeaux;
        float progression = 0f;
        while (progression < 1f)
        {
            progression = Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - debut) / DureeFonduBandeaux);
            float alpha = Mathf.SmoothStep(0f, 1f, progression);
            bandeauJoueur1.alpha = alpha;
            bandeauJoueur2.alpha = alpha;
            yield return null;
        }
    }

    private void OnDestroy()
    {
        if (plateau == null) return;
        plateau.SetActive(false);
        Destroy(plateau);
    }
}
