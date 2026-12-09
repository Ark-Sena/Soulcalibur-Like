using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ListeCoups : MonoBehaviour, IMoveHandler
{
    [Serializable]
    private class Ligne
    {
        public TMP_Text nom;
        public TMP_Text soulcalibur;
        public TMP_Text xbox;
        public TMP_Text hauteurs;
        public Image fond;
        public Image entete;
    }

    [SerializeField] private RepertoireCoups repertoire;
    [SerializeField] private Button[] onglets;
    [SerializeField] private Ligne[] lignes;
    [SerializeField] private TMP_Text pagination;
    [SerializeField] private Button precedent;
    [SerializeField] private Button suivant;
    [SerializeField] private Sprite fondCommande;
    [SerializeField] private Sprite fondCommandeChoisie;
    [SerializeField] private Sprite fondTitre;
    [SerializeField] private Sprite fondTitreChoisi;
    [SerializeField] private Sprite ongletActif;
    [SerializeField] private Sprite ongletInactif;
    [SerializeField] private Scrollbar ascenseur;

    private int categorie;
    private int selection;
    private int Page => lignes != null && lignes.Length > 0 ? selection / lignes.Length : 0;

    public void Ouvrir()
    {
        ChoisirCategorie(0);
    }

    public void ChoisirCategorie(int index)
    {
        if (repertoire == null || repertoire.NombreCategories == 0) return;

        categorie = Mathf.Clamp(index, 0, repertoire.NombreCategories - 1);
        selection = 0;

        for (int i = 0; i < onglets.Length; i++)
        {
            if (i >= repertoire.NombreCategories) continue;
            TMP_Text titre = onglets[i].GetComponentInChildren<TMP_Text>();
            if (titre != null) titre.text = repertoire.LireCategorie(i).nom;
            onglets[i].image.sprite = i == categorie ? ongletActif : ongletInactif;
        }

        AfficherPage();
        EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    public void ChangerPage(int sens)
    {
        if (lignes == null || lignes.Length == 0) return;

        int totalPages = NombrePages();
        selection = ((Page + sens + totalPages) % totalPages) * lignes.Length;
        AfficherPage();
        EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    public void SelectionnerLigne(int ligne)
    {
        if (lignes == null || lignes.Length == 0) return;

        RepertoireCoups.Coup[] coups = LireCoupsActuels();
        int index = Page * lignes.Length + ligne;
        if (index < 0 || index >= coups.Length) return;

        selection = index;
        AfficherPage();
        EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    public void OnMove(AxisEventData navigation)
    {
        if (repertoire == null || repertoire.NombreCategories == 0) return;

        switch (navigation.moveDir)
        {
            case MoveDirection.Left:
                ChoisirCategorie((categorie + repertoire.NombreCategories - 1) % repertoire.NombreCategories);
                break;
            case MoveDirection.Right:
                ChoisirCategorie((categorie + 1) % repertoire.NombreCategories);
                break;
            case MoveDirection.Up:
            case MoveDirection.Down:
                int totalCoups = LireCoupsActuels().Length;
                if (totalCoups == 0) break;

                int sens = navigation.moveDir == MoveDirection.Down ? 1 : -1;
                selection = (selection + sens + totalCoups) % totalCoups;
                AfficherPage();
                break;
        }
        navigation.Use();
    }

    private RepertoireCoups.Coup[] LireCoupsActuels()
    {
        if (repertoire == null || categorie < 0 || categorie >= repertoire.NombreCategories)
            return Array.Empty<RepertoireCoups.Coup>();

        return repertoire.LireCategorie(categorie).coups ?? Array.Empty<RepertoireCoups.Coup>();
    }

    private int NombrePages()
    {
        if (lignes == null || lignes.Length == 0) return 1;
        int totalCoups = LireCoupsActuels().Length;
        return Mathf.Max(1, Mathf.CeilToInt((float)totalCoups / lignes.Length));
    }

    private void AfficherPage()
    {
        if (lignes == null || lignes.Length == 0) return;

        RepertoireCoups.Coup[] coups = LireCoupsActuels();
        for (int i = 0; i < lignes.Length; i++)
        {
            int index = Page * lignes.Length + i;
            Ligne ligne = lignes[i];
            bool visible = index < coups.Length;
            ligne.fond.gameObject.SetActive(visible);
            if (!visible) continue;

            ligne.nom.text = $"{index + 1}  {coups[index].nom}";
            ligne.soulcalibur.text = coups[index].soulcalibur;
            ligne.xbox.text = coups[index].xbox;
            ligne.hauteurs.text = coups[index].hauteurs;
            ligne.fond.sprite = index == selection ? fondCommandeChoisie : fondCommande;
            ligne.entete.sprite = index == selection ? fondTitreChoisi : fondTitre;
        }

        int totalPages = NombrePages();
        pagination.text = $"{Page + 1} / {totalPages}";
        precedent.interactable = suivant.interactable = totalPages > 1;
        ascenseur.size = coups.Length > 0 ? Mathf.Min(1f, (float)lignes.Length / coups.Length) : 1f;
        ascenseur.SetValueWithoutNotify(totalPages > 1 ? 1f - (float)Page / (totalPages - 1) : 1f);
    }
}