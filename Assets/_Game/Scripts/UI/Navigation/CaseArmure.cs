using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class CaseArmure : MonoBehaviour, ISelectHandler
{
    [SerializeField] private TMP_Text libelle;
    [SerializeField] private Image pastille;
    [SerializeField] private Image bandeTissu;
    [SerializeField] private GameObject cadre;
    [SerializeField] private GameObject losange;
    [SerializeField] private TMP_Text repere;

    private Action choisir;
    public Button Bouton { get; private set; }

    public void Initialiser(Action selection)
    {
        choisir = selection;
        Bouton = GetComponent<Button>();
        Bouton.onClick.AddListener(() => choisir());
    }

    public void OnSelect(BaseEventData evenement)
    {
        // Un déplacement au clavier ou à la manette prévisualise la couleur immédiatement.
        if (evenement is AxisEventData) choisir?.Invoke();
    }

    public void Afficher(CatalogueArmures.Coloris coloris, bool selectionnee, string autreJoueur)
    {
        libelle.text = coloris.nom;
        pastille.color = coloris.couleurPastille;
        bandeTissu.color = coloris.couleurPastilleSecondaire;
        bandeTissu.enabled = bandeTissu.color.a > 0.001f;
        cadre.SetActive(selectionnee);
        losange.SetActive(selectionnee);
        repere.text = autreJoueur;
    }
}
