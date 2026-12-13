using UnityEngine;

[DisallowMultipleComponent]
public sealed class BattleArenaLoader : MonoBehaviour
{
    [Tooltip("Arène utilisée lorsque Battle est lancée directement depuis l'éditeur.")]
    [SerializeField] private Arena areneParDefaut;

    public Arena AreneSelectionnee => GameModeSelection.AreneChoisie != null ? GameModeSelection.AreneChoisie : areneParDefaut;

    public Arena ChargerArene(Transform bleu, Transform rouge)
    {
        Arena modele = AreneSelectionnee;
        if (modele == null || modele.DepartBleu == null || modele.DepartRouge == null)
        {
            Debug.LogError("Le prefab d'arène doit fournir deux points de départ.", modele);
            return null;
        }

        Arena arene = Instantiate(modele);
        arene.name = modele.name;
        arene.AppliquerAmbiance();

        PlacerCombattant(bleu, arene.DepartBleu);
        PlacerCombattant(rouge, arene.DepartRouge);
        if (TryGetComponent(out AmbianceArene ambiance))
            ambiance.Jouer(arene, bleu, rouge);
        return arene;
    }

    private static void PlacerCombattant(Transform combattant, Transform depart)
    {
        // Les départs sont au sol ; certains combattants ont leur pivot au centre.
        Collider forme = combattant.GetComponent<Collider>();
        float hauteurPivot = forme != null ? combattant.position.y - forme.bounds.min.y : 0;
        Vector3 position = depart.position + Vector3.up * hauteurPivot;
        FighterMotor moteur = combattant.GetComponent<FighterMotor>();
        if (moteur != null) moteur.Replacer(position, depart.rotation);
        else combattant.SetPositionAndRotation(position, depart.rotation);
    }
}
