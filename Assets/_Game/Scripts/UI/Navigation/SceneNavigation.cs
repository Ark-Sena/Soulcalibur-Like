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
        GameModeSelection.ModeChoisi = mode;
        GameModeSelection.ComportementChoisi = comportement;
        LoadScene("ArenaSelection");
    }

    public void LoadScene(string sceneName)
    {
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
