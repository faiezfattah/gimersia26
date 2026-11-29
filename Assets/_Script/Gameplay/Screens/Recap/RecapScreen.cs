using System.Threading;
using Cysharp.Threading.Tasks;
using Gimersia.Feature.Screens;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#nullable enable
public class RecapScreen : Screens
{
    RectTransform _rect;
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI TargetText;
    public TextMeshProUGUI FlavorText;
    public Button RetryButton;
    public Button ContinueButton;
    public Image BusIcon;
    
    [Header("Settings")]
    public float AnimationDuration = 1f;
    public float ScoreAnimDuration = 0.5f;
    public string Flavor1 = "Did you even try?";
    public string Flavor50 = "I mean... not bad";
    public string Flavor99 = "Amazing work!";
    public string Flavor100 = "Perfection!";
    public string Flavor101 = "That's possible??? Comment with your solution!";
    public static UniTaskCompletionSource<RecapResult>? ResultSource;

    void Awake()
    {
        _rect = (RectTransform)transform;
    }
    public enum RecapResult
    {
        Continue,
        Retry,
    }
    public struct RecapScreenData
    {
        public int Score { get; set; }
        public int Target { get; set; }
        public float Rating { get; set; }
        public Sprite BusIcon { get; set; }
    }

    override public async UniTask Show(CancellationToken token, object data)
    {
        ResultSource = new();

        CanvasGroup.alpha = 1f;
        CanvasGroup.blocksRaycasts = true;
        CanvasGroup.interactable = true;
        
        if (data is not RecapScreenData recapData)
        {
            Debug.LogError("Invalid data type for RecapScreen");
            return;
        }
        
        BusIcon.sprite = recapData.BusIcon;

        await LMotion
            .Create(-Screen.height, 0f, AnimationDuration)
            .WithEase(Ease.OutQuad)
            .BindToAnchoredPositionY(_rect)
            .ToUniTask(token);

        await LMotion.Create(0, recapData.Score, ScoreAnimDuration)
            .BindToText(ScoreText)
            .ToUniTask(token);

        await LMotion.Create(0, recapData.Target, ScoreAnimDuration)
            .BindToText(TargetText)
            .ToUniTask(token);

        FlavorText.text = recapData.Rating switch
        {
            < 0.5f => Flavor1,
            <= 0.5f => Flavor50,
            < 1f => Flavor99,
            1f => Flavor100,
            _ => Flavor101,
        };
        
        await LMotion
            .Create(0, FlavorText.text.Length, ScoreAnimDuration)
            .BindToMaxVisibleCharacters(FlavorText)
            .ToUniTask(token);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);

        var clickedIndex = await UniTask.WhenAny(
            RetryButton.OnClickAsync(cts.Token),
            ContinueButton.OnClickAsync(cts.Token)
        );
        Debug.Log($"Clicked index: {clickedIndex}");
        
        cts.Cancel();

        ResultSource?.TrySetResult(clickedIndex == 0
            ? RecapResult.Retry
            : RecapResult.Continue
        );
        
        ScoreText.text = "";
        TargetText.text = "";
        FlavorText.text = "";
    }
    override public async UniTask Hide(CancellationToken token, object data)
    {
        ResultSource = null;
        
        ScoreText.text = "";
        TargetText.text = "";
        FlavorText.text = "";
        
        await LMotion
            .Create(0f, Screen.height, AnimationDuration)
            .WithEase(Ease.OutQuad)
            .BindToAnchoredPositionY(_rect)
            .ToUniTask(token);

        CanvasGroup.alpha = 0f;
        CanvasGroup.blocksRaycasts = false;
        CanvasGroup.interactable = false;
    }
}
