using Alchemy.Inspector;
using Cysharp.Threading.Tasks;
using Gimersia.Feature.Screens;
using Gimersia.Gameplay.Screen;
using UnityEngine.SceneManagement;

public class MainMenuScreen : Screens
{
    public string GameSceneName = "Main";
    public SceneSwitcher SceneSwitcher;
    public TitleLettersPopIn Title;
    public ButtonFeedback[] ButtonFeedback;
    public int ButtonDelay = 300;
    
    void Start()
    {
        PlayAnimation().Forget();
    }
    [Button]
    async UniTaskVoid PlayAnimation()
    {
        
        foreach (var feedback in ButtonFeedback)
        {
            feedback.Hide(0).Forget();
        }
        
        await Title.Play();

        await UniTask.Delay(ButtonDelay);
        
        foreach (var feedback in ButtonFeedback)
        {
            feedback.Show().Forget();
            await UniTask.Delay(ButtonDelay);
        }
    }

    public void Play()
    {
        if (SceneSwitcher != null)
        {
            SceneSwitcher.LoadSceneByName(GameSceneName);
            return;
        }

        SceneManager.LoadScene(GameSceneName);
    }

    public void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
