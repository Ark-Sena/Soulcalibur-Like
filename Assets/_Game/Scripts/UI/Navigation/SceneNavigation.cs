using UnityEngine;

public class SceneNavigation : MonoBehaviour
{
    public void LancerVersus() => LancerCombat(GameMode.Versus, null);

    public void LancerTraining(TrainingBehavior comportement)
    {
        LancerCombat(GameMode.Training, comportement);
    }

    private void LancerCombat(GameMode mode, TrainingBehavior? comportement)
    {
        if (TransitionScene.EnCours) return;
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        GameModeSelection.ModeChoisi = mode;
        GameModeSelection.ComportementChoisi = comportement;
        LoadScene(ScenesJeu.CharacterSelection);
    }

    public void LoadScene(string sceneName)
    {
        if (TransitionScene.Charger(sceneName))
            MenuAudio.JouerSon(TypeSonMenu.Transition);
    }

    public static string LibelleMode(string separateur)
    {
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
