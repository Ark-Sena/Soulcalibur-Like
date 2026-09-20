using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InterfaceCombat : MonoBehaviour
{
    [Header("État du combat")]
    [Range(0f, 1f)] public float vieBleue = 1f;
    [Range(0f, 1f)] public float vieRouge = 1f;
    [Min(0f)] public float tempsRestant = 60f;
    public bool decompteActif = true;
    [Min(1)] public int round = 1;
    [Range(0, 2)] public int victoiresBleues;
    [Range(0, 2)] public int victoiresRouges;

    [Header("Éléments de l’interface")]
    [SerializeField] private Slider barreVieBleue;
    [SerializeField] private Slider barreVieRouge;
    [SerializeField] private TMP_Text texteTemps;
    [SerializeField] private TMP_Text texteRound;
    [SerializeField] private Image[] marqueursBleus;
    [SerializeField] private Image[] marqueursRouges;

    private void Update()
    {
        if (decompteActif)
            tempsRestant = Mathf.Max(0f, tempsRestant - Time.deltaTime);

        ActualiserAffichage();
    }

    private void OnValidate()
    {
        ActualiserAffichage();
    }

    public void AjouterVictoireBleue()
    {
        victoiresBleues = Mathf.Min(2, victoiresBleues + 1);
        ActualiserAffichage();
    }

    public void AjouterVictoireRouge()
    {
        victoiresRouges = Mathf.Min(2, victoiresRouges + 1);
        ActualiserAffichage();
    }

    public void ActualiserAffichage()
    {
        if (barreVieBleue != null) barreVieBleue.SetValueWithoutNotify(vieBleue);
        if (barreVieRouge != null) barreVieRouge.SetValueWithoutNotify(vieRouge);
        if (texteTemps != null) texteTemps.text = Mathf.CeilToInt(Mathf.Max(0f, tempsRestant)).ToString("00");
        if (texteRound != null) texteRound.text = "ROUND " + round;
        ActualiserMarqueurs(marqueursBleus, victoiresBleues);
        ActualiserMarqueurs(marqueursRouges, victoiresRouges);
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
