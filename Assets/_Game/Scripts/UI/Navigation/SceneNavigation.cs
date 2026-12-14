using UnityEngine;

public class SceneNavigation : MonoBehaviour
{
    public void LancerArcade() => LancerCombat(GameMode.Arcade);

    public void LancerVsCpu(DifficulteIA difficulte, ProfilIA profil)
    {
        LancerCombat(GameMode.VsCpu, difficulte: difficulte, profil: profil);
    }

    public void LancerVersus() => LancerCombat(GameMode.Versus);

    public void LancerTraining(TrainingBehavior comportement)
    {
        LancerCombat(GameMode.Training, comportement);
    }

    private void LancerCombat(GameMode mode, TrainingBehavior? comportement = null,
        DifficulteIA difficulte = DifficulteIA.Normal, ProfilIA profil = null)
    {
        if (TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        GameModeSelection.ModeChoisi = mode;
        GameModeSelection.ComportementChoisi = comportement;
        GameModeSelection.Difficulte = difficulte;
        GameModeSelection.ProfilActif = profil;
        LoadScene(ScenesJeu.CharacterSelection);
    }

    public void LoadScene(string sceneName)
    {
        if (TransitionScene.Charger(sceneName))
            MenuAudio.JouerSon(TypeSonMenu.Transition);
    }

    public static string RoleJoueur2 => GameModeSelection.ModeChoisi switch
    {
        GameMode.Training => "MANNEQUIN",
        GameMode.Arcade => $"CPU — {GameModeSelection.TitreStage}",
        GameMode.VsCpu => "CPU",
        _ => "JOUEUR 2"
    };

    public static string LibelleMode(string separateur)
    {
        if (GameModeSelection.ModeChoisi == GameMode.Arcade) return "Arcade";
        if (GameModeSelection.ModeChoisi == GameMode.VsCpu) return $"VS CPU{separateur}{GameModeSelection.Difficulte}";
        if (GameModeSelection.ModeChoisi == GameMode.Versus) return "Versus";
        string comportement = GameModeSelection.ComportementChoisi switch
        {
            TrainingBehavior.Guard => "Garde",
            TrainingBehavior.Attack => "Attaque",
            _ => "Immobile"
        };
        return $"Entraînement{separateur}{comportement}";
    }

    public void Quit()
    {
        if (TransitionScene.EnCours) return;
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
