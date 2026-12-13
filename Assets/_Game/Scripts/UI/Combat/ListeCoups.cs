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
    [SerializeField] private TMP_Text bandeauCommandes;

    private int categorie;
    private int selection;
    private int Page => lignes != null && lignes.Length > 0 ? selection / lignes.Length : 0;
    public int NombreTotalCoups => repertoire != null ? repertoire.NombreTotalCoups : 0;

    public void Ouvrir()
    {
        if (bandeauCommandes != null)
            bandeauCommandes.text = ConstruireBandeauCommandes();
        ChoisirCategorie(0, silencieux: true);
    }

    private static string ConstruireBandeauCommandes()
    {
        PanneauCommandes commandes = FindAnyObjectByType<PanneauCommandes>(FindObjectsInactive.Include);
        UnityEngine.InputSystem.InputActionAsset actions = commandes != null ? commandes.ActionsEntree : null;
        if (actions == null)
            return "Xbox/Clavier   A=B/Z  -  B=X/X  -  K=Y/C  -  G=A,LT,RT/V  -  Prises A+G, B+G";

        string a = $"{PanneauCommandes.FormaterTouche(actions, "Player", "Horizontal", "Gamepad", true)}/{PanneauCommandes.FormaterTouche(actions, "Player", "Horizontal", "Keyboard&Mouse", true)}";
        string b = $"{PanneauCommandes.FormaterTouche(actions, "Player", "Vertical", "Gamepad", true)}/{PanneauCommandes.FormaterTouche(actions, "Player", "Vertical", "Keyboard&Mouse", true)}";
        string k = $"{PanneauCommandes.FormaterTouche(actions, "Player", "Kick", "Gamepad", true)}/{PanneauCommandes.FormaterTouche(actions, "Player", "Kick", "Keyboard&Mouse", true)}";
        string g = $"{PanneauCommandes.FormaterTouche(actions, "Player", "Guard", "Gamepad", true)}/{PanneauCommandes.FormaterTouche(actions, "Player", "Guard", "Keyboard&Mouse", true)}";
        return $"Xbox/Clavier   A={a}  -  B={b}  -  K={k}  -  G={g}  -  Prises A+G, B+G";
    }

    public void ChoisirCategorie(int index) => ChoisirCategorie(index, silencieux: false);

    private void ChoisirCategorie(int index, bool silencieux)
    {
        if (repertoire == null || repertoire.NombreCategories == 0) return;
        if (!silencieux) MenuAudio.JouerSon(TypeSonMenu.ChangementPage);

        categorie = Mathf.Clamp(index, 0, repertoire.NombreCategories - 1);
        selection = 0;

        if (onglets != null)
        {
            for (int i = 0; i < onglets.Length; i++)
            {
                Button onglet = onglets[i];
                if (onglet == null) continue;

                bool disponible = i < repertoire.NombreCategories;
                onglet.gameObject.SetActive(disponible);
                if (!disponible) continue;

                TMP_Text titre = onglet.GetComponentInChildren<TMP_Text>();
                if (titre != null) titre.text = repertoire.LireCategorie(i).nom;
                if (onglet.image != null)
                    onglet.image.sprite = i == categorie ? ongletActif : ongletInactif;
            }
        }

        AfficherPage();
        EventSystem.current?.SetSelectedGameObject(gameObject);
    }

    public void ChangerPage(int sens)
    {
        if (lignes == null || lignes.Length == 0) return;
        MenuAudio.JouerSon(TypeSonMenu.ChangementPage);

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
        MenuAudio.JouerSon(TypeSonMenu.Curseur);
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
                MenuAudio.JouerSon(TypeSonMenu.Curseur);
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
        if (pagination != null) pagination.text = $"{Page + 1} / {totalPages}";
        if (precedent != null) precedent.interactable = totalPages > 1;
        if (suivant != null) suivant.interactable = totalPages > 1;
        if (ascenseur != null)
        {
            ascenseur.size = coups.Length > 0 ? Mathf.Min(1f, (float)lignes.Length / coups.Length) : 1f;
            ascenseur.SetValueWithoutNotify(totalPages > 1 ? 1f - (float)Page / (totalPages - 1) : 1f);
        }
    }
}