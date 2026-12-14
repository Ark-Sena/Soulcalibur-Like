using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GrilleArmures : MonoBehaviour
{
    private const int Colonnes = 4;

    [Serializable]
    private class Onglet
    {
        public Button bouton;
        public Image pastille;
        public Image bandeTissu;
        public TMP_Text texte;
        public GameObject soulignement;

        public void Afficher(CatalogueArmures.Coloris coloris, string titre, bool actif)
        {
            pastille.color = coloris.couleurPastille;
            bandeTissu.color = coloris.couleurPastilleSecondaire;
            bandeTissu.enabled = bandeTissu.color.a > 0.001f;
            texte.text = titre;
            soulignement.SetActive(actif);
        }
    }

    [SerializeField] private CatalogueArmures catalogue;
    [SerializeField] private Onglet gauche;
    [SerializeField] private Onglet droite;
    [SerializeField] private CaseArmure[] cases;
    [SerializeField] private Button precedent;
    [SerializeField] private Button suivant;
    [SerializeField] private TMP_Text pagination;
    [SerializeField] private TMP_Text statut;
    [SerializeField] private TMP_Text aideEntrees;
    [SerializeField] private GameObject couleursIdentiques;
    [SerializeField] private InputAction changerJoueur;

    private Action actualiserApercus;
    private string roleDroite;
    private bool joueur2;
    private int page;

    private bool Arcade => GameModeSelection.ModeChoisi == GameMode.Arcade;
    private int Choix => joueur2 ? GameModeSelection.VarianteJoueur2 : GameModeSelection.VarianteJoueur1;
    private int NombrePages => (catalogue.Nombre + cases.Length - 1) / cases.Length;
    private string RepereDroite => GameModeSelection.ContreIA ? "CPU" : "J2";

    private void OnEnable() => changerJoueur.Enable();
    private void OnDisable() => changerJoueur.Disable();
    private void OnDestroy() => changerJoueur.Dispose();

    public void Initialiser(string role, Action actualiser)
    {
        if (catalogue == null || catalogue.Nombre == 0)
        {
            gameObject.SetActive(false);
            return;
        }

        actualiserApercus = actualiser;
        roleDroite = GameModeSelection.ModeChoisi == GameMode.Versus ? "J2" : role;
        gauche.bouton.onClick.AddListener(() => ChangerJoueur(false));
        droite.bouton.onClick.AddListener(() => ChangerJoueur(true));
        droite.bouton.interactable = !Arcade;
        if (!Arcade) aideEntrees.text += "        LB / RB ou Tab    Joueur";
        precedent.onClick.AddListener(() => ChangerPage(-1));
        suivant.onClick.AddListener(() => ChangerPage(1));
        for (int i = 0; i < cases.Length; i++)
        {
            int position = i;
            cases[i].Initialiser(() => Choisir(position));
        }

        int j1 = catalogue.Borner(GameModeSelection.VarianteJoueur1);
        int j2 = GameModeSelection.VarianteJoueur2;
        if (Arcade && catalogue.Nombre > 1)
            j2 = (j1 + UnityEngine.Random.Range(1, catalogue.Nombre)) % catalogue.Nombre;
        GameModeSelection.ChoisirArmures(catalogue, j1, j2);
        actualiserApercus();
        AfficherChoix();
    }

    private void Update()
    {
        if (!Arcade && changerJoueur.WasPressedThisFrame()) ChangerJoueur(!joueur2);
    }

    private void ChangerJoueur(bool second)
    {
        if (TransitionScene.EnCours || (second && Arcade)) return;
        joueur2 = second;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        AfficherChoix();
    }

    private void AfficherChoix()
    {
        page = Choix / cases.Length;
        AfficherPage();
        EventSystem.current.SetSelectedGameObject(cases[Choix % cases.Length].gameObject);
    }

    private void ChangerPage(int sens)
    {
        if (TransitionScene.EnCours || NombrePages < 2) return;
        page = (page + sens + NombrePages) % NombrePages;
        MenuAudio.JouerSon(TypeSonMenu.ChangementPage);
        AfficherPage();
    }

    private void Choisir(int position)
    {
        if (TransitionScene.EnCours) return;
        int index = page * cases.Length + position;
        if (index >= catalogue.Nombre || index == Choix) return;
        GameModeSelection.ChoisirArmures(catalogue,
            joueur2 ? GameModeSelection.VarianteJoueur1 : index,
            joueur2 ? index : GameModeSelection.VarianteJoueur2);
        MenuAudio.IgnorerCurseurCetteFrame();
        MenuAudio.JouerSon(TypeSonMenu.ChangerCostume);
        actualiserApercus();
        ActualiserCouleurs();
    }

    private void AfficherPage()
    {
        pagination.text = $"Page {page + 1} / {NombrePages}";
        int nombre = Mathf.Min(cases.Length, catalogue.Nombre - page * cases.Length);
        for (int i = 0; i < cases.Length; i++)
            cases[i].gameObject.SetActive(i < nombre);

        ReglerNavigation(nombre);
        ActualiserCouleurs();
    }

    private void ActualiserCouleurs()
    {
        int j1 = GameModeSelection.VarianteJoueur1;
        int j2 = GameModeSelection.VarianteJoueur2;
        var a = catalogue.Lire(j1);
        var b = catalogue.Lire(j2);
        gauche.Afficher(a, $"J1    {a.nom}", !joueur2);
        droite.Afficher(b, Arcade ? "CPU · 5 ARMURES DIFFÉRENTES" : $"{roleDroite}    {b.nom}", joueur2);
        couleursIdentiques.SetActive(!Arcade && j1 == j2);
        string joueur = joueur2 ? roleDroite : "J1";
        statut.text = $"Sélection de {joueur} · {catalogue.Lire(Choix).nom}";

        for (int i = 0; i < cases.Length; i++)
        {
            int index = page * cases.Length + i;
            if (index >= catalogue.Nombre) break;
            bool autre = !Arcade && index == (joueur2 ? j1 : j2);
            string repere = autre ? (joueur2 ? "J1" : RepereDroite) : "";
            cases[i].Afficher(catalogue.Lire(index), index == Choix, repere);
        }
    }

    // Les liens de la dernière page restent valides même si elle est incomplète.
    private void ReglerNavigation(int nombre)
    {
        for (int i = 0; i < nombre; i++)
        {
            int colonne = i % Colonnes;
            bool aGauche = colonne < Colonnes / 2;
            Button haut = aGauche || Arcade ? gauche.bouton : droite.bouton;
            Button bas = aGauche ? precedent : suivant;
            cases[i].Bouton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = colonne > 0 ? cases[i - 1].Bouton : precedent,
                selectOnRight = colonne < Colonnes - 1 && i + 1 < nombre ? cases[i + 1].Bouton : suivant,
                selectOnUp = i >= Colonnes ? cases[i - Colonnes].Bouton : haut,
                selectOnDown = i + Colonnes < nombre ? cases[i + Colonnes].Bouton : bas
            };
        }

        Navigation nav = gauche.bouton.navigation;
        nav.selectOnRight = Arcade ? null : droite.bouton;
        gauche.bouton.navigation = nav;
        nav = droite.bouton.navigation;
        nav.selectOnDown = cases[Mathf.Min(Colonnes - 1, nombre - 1)].Bouton;
        droite.bouton.navigation = nav;
        nav = precedent.navigation;
        nav.selectOnUp = cases[(nombre - 1) / Colonnes * Colonnes].Bouton;
        precedent.navigation = nav;
        nav = suivant.navigation;
        nav.selectOnUp = cases[nombre - 1].Bouton;
        suivant.navigation = nav;
    }
}
