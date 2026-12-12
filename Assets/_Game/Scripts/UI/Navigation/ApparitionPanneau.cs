using System.Collections;
using UnityEngine;

// Les panneaux restent navigables pendant l'entrée, y compris à temps de jeu arrêté.
[RequireComponent(typeof(CanvasGroup))]
[DisallowMultipleComponent]
public sealed class ApparitionPanneau : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float duree = 0.16f;
    [SerializeField] private RectTransform contenu;
    [SerializeField] private Vector2 decalage = new Vector2(0f, -18f);

    private CanvasGroup groupe;
    private Vector2 positionRepos;

    private void Awake()
    {
        groupe = GetComponent<CanvasGroup>();
        if (contenu != null) positionRepos = contenu.anchoredPosition;
    }

    private void OnEnable() => StartCoroutine(Apparaitre());

    private IEnumerator Apparaitre()
    {
        float debut = Time.unscaledTime;
        float progression = 0f;
        while (progression < 1f)
        {
            progression = Mathf.Clamp01((Time.unscaledTime - debut) / duree);
            groupe.alpha = Mathf.SmoothStep(0f, 1f, progression);
            if (contenu != null)
                contenu.anchoredPosition = positionRepos + decalage * (1f - groupe.alpha);
            yield return null;
        }
    }
}
