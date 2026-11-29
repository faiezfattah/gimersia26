using System.Threading;
using Alchemy.Inspector;
using Cysharp.Threading.Tasks;
using Gimersia.Feature.Screens;
using Gimersia.Gameplay.Screen;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuScreen : Screens
{
    public string GameSceneName = "Main";
    public SceneSwitcher SceneSwitcher;
    public TitleLettersPopIn Title;
    public ButtonFeedback[] ButtonFeedback;
    public int ButtonDelay = 300;
    public static UniTaskCompletionSource PlayButton = new();
    
    public override async UniTask Show(CancellationToken token, object data)
    {
        base.Show(token, data).Forget();
        PlayAnimation().Forget();
        PlayButton = new();
    }

    [Button]
    async UniTask PlayAnimation()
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
        PlayButton.TrySetResult();
        Debug.Log("Play button");
    }

    public void Exit()
    {
        PlayButton.TrySetCanceled();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
