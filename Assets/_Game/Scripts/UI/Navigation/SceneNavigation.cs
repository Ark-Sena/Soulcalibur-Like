using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneNavigation : MonoBehaviour
{
    public void LancerVersus() => LancerCombat(GameMode.Versus, null);

    public void LancerTraining(TrainingBehavior comportement)
    {
        LancerCombat(GameMode.Training, comportement);
    }

    private void LancerCombat(GameMode mode, TrainingBehavior? comportement)
    {
        MenuAudio.JouerSon(TypeSonMenu.Valider);
        GameModeSelection.ModeChoisi = mode;
        GameModeSelection.ComportementChoisi = comportement;
        LoadScene("ArenaSelection");
    }

    public void LoadScene(string sceneName)
    {
        MenuAudio.JouerSon(TypeSonMenu.Transition);
        SceneManager.LoadScene(sceneName);
    }

    public void Quit()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
