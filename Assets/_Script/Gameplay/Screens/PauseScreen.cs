using Cysharp.Threading.Tasks;
using Gimersia.Feature.Screens;
using Reflex.Attributes;
using UnityEngine.SceneManagement;

namespace Gimersia.Gameplay.Screen
{
    public class PauseScreen : Screens
    {
        [Inject] ScreenManager _screens;
        public void MainMenu() {
            _screens.ShowScreen("MainMenu").Forget();
        }
    }
}