using System.Collections;
using TMPro;
using UnityEngine;

public sealed class VueVersus : MonoBehaviour
{
    [SerializeField] private TMP_Text varianteJoueur1;
    [SerializeField] private TMP_Text varianteJoueur2;
    [SerializeField] private TMP_Text arene;
    [SerializeField] private RectTransform portraitJoueur1;
    [SerializeField] private RectTransform portraitJoueur2;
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
        arene.text = nomArene.ToUpperInvariant();

        // Les caméras d'aperçu travaillent en unités de scène, hors du Canvas mis à l'échelle.
        plateau.transform.SetParent(null, false);
        plateau.SetActive(true);
        // Les deux modèles de présentation gardent la même pose pendant le glissement.
        float temps = poseBuste.length * instantPose;
        poseBuste.SampleAnimation(modeleJoueur1.gameObject, temps);
        poseBuste.SampleAnimation(modeleJoueur2.gameObject, temps);
        StartCoroutine(AnimerEntree());
    }

    private IEnumerator AnimerEntree()
    {
        Canvas.ForceUpdateCanvases();
        Vector2 reposJoueur1 = portraitJoueur1.anchoredPosition;
        Vector2 reposJoueur2 = portraitJoueur2.anchoredPosition;
        Vector2 trajet = Vector2.right * (((RectTransform)transform).rect.width * 0.5f);
        double debut = Time.unscaledTimeAsDouble + delaiEntree;
        float progression = 0f;
        while (progression < 1f)
        {
            progression = Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - debut) / dureeEntree);
            Vector2 decalage = trajet * (1f - Mathf.SmoothStep(0f, 1f, progression));
            portraitJoueur1.anchoredPosition = reposJoueur1 - decalage;
            portraitJoueur2.anchoredPosition = reposJoueur2 + decalage;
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
