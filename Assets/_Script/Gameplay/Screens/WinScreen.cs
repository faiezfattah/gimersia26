using Cysharp.Threading.Tasks;
using Gimersia.Feature.Screens;
using Reflex.Attributes;
using UnityEngine.SceneManagement;

public class WinScreen : Screens
{
    [Inject] ScreenManager _screens;
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void ExitGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
