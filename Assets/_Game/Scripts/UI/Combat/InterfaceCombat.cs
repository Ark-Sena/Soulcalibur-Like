using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InterfaceCombat : MonoBehaviour
{
    [SerializeField] private BattleManager gestionnaire;

    [Header("Éléments de l’interface")]
    [SerializeField] private TMP_Text texteTemps;
    [SerializeField] private TMP_Text texteRound;
    [SerializeField] private Image[] marqueursBleus;
    [SerializeField] private Image[] marqueursRouges;

    [Header("Fin du Versus")]
    [SerializeField] private GameObject panneauResultat;
    [SerializeField] private TMP_Text resultat;
    [SerializeField] private Button boutonRevanche;
    [SerializeField] private EventSystem systemeEvenements;

    private void OnEnable()
    {
        if (gestionnaire == null) return;
        gestionnaire.EtatModifie += ActualiserAffichage;
        ActualiserAffichage();
    }

    private void OnDisable()
    {
        if (gestionnaire != null)
            gestionnaire.EtatModifie -= ActualiserAffichage;
    }
    private void ActualiserAffichage()
    {
        if (texteTemps != null) texteTemps.text = gestionnaire.SecondesRestantes.ToString("00");
        if (texteRound != null) texteRound.text = gestionnaire.MessageRound;
        ActualiserMarqueurs(marqueursBleus, gestionnaire.VictoiresBleues);
        ActualiserMarqueurs(marqueursRouges, gestionnaire.VictoiresRouges);
        if (gestionnaire.MatchTermine && !panneauResultat.activeSelf)
        {
            resultat.text = $"{gestionnaire.MessageRound}\n{gestionnaire.VictoiresBleues} - {gestionnaire.VictoiresRouges}";
            texteRound.gameObject.SetActive(false);
            panneauResultat.SetActive(true);
            systemeEvenements.sendNavigationEvents = true;
            systemeEvenements.SetSelectedGameObject(boutonRevanche.gameObject);
        }
    }

    private static void ActualiserMarqueurs(Image[] marqueurs, int victoires)
    {
        if (marqueurs == null) return;
        for (int i = 0; i < marqueurs.Length; i++)
            if (marqueurs[i] != null)
                marqueurs[i].enabled = i < victoires;
    }
}

