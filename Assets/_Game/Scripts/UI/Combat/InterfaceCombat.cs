using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InterfaceCombat : MonoBehaviour
{
    [SerializeField] private BattleManager gestionnaire;

    [Header("Éléments de l’interface")]
    [SerializeField] private TMP_Text texteTemps;
    [SerializeField] private TMP_Text texteRound;
    [SerializeField] private Image[] marqueursBleus;
    [SerializeField] private Image[] marqueursRouges;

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
        if (texteTemps != null) texteTemps.text = Mathf.CeilToInt(Mathf.Max(0f, gestionnaire.TempsRestant)).ToString("00");
        if (texteRound != null) texteRound.text = string.IsNullOrEmpty(gestionnaire.MessageRound) ? "ROUND " + gestionnaire.NumeroRound : gestionnaire.MessageRound;
        ActualiserMarqueurs(marqueursBleus, gestionnaire.VictoiresBleues);
        ActualiserMarqueurs(marqueursRouges, gestionnaire.VictoiresRouges);
    }

    private static void ActualiserMarqueurs(Image[] marqueurs, int victoires)
    {
        if (marqueurs == null) return;
        for (int i = 0; i < marqueurs.Length; i++)
            if (marqueurs[i] != null)
                marqueurs[i].color = i < victoires
                    ? new Color(1f, 0.78f, 0.2f)
                    : new Color(0.24f, 0.27f, 0.32f);
    }
}

