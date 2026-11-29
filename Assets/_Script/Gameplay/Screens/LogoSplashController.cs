using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gimersia.Gameplay.Screen
{
    public class LogoSplashController : MonoBehaviour
    {
        [SerializeField] private GameObject[] logos;
        [SerializeField] private float fadeDuration = 0.2f;
        [SerializeField] private float longDuration = 1.1f;
        [SerializeField] private float shortDuration = 0.25f;
        [SerializeField, Range(0.5f, 1f)] private float finalLogoScale = 0.6f;
        [SerializeField] private string nextSceneName = "MainMenu";

        private CanvasGroup[] _canvasGroups;
        private Vector3[] _baseLogoScales;

        private void Start()
        {
            if (logos == null || logos.Length < 3)
            {
                Debug.LogError("LogoSplashController requires at least 3 logo GameObjects.", this);
                enabled = false;
                return;
            }

            _canvasGroups = new CanvasGroup[logos.Length];
            _baseLogoScales = new Vector3[logos.Length];

            for (int i = 0; i < logos.Length; i++)
            {
                if (logos[i] == null)
                {
                    Debug.LogError("LogoSplashController has an unassigned logo GameObject.", this);
                    enabled = false;
                    return;
                }

                _baseLogoScales[i] = logos[i].transform.localScale;
                _canvasGroups[i] = logos[i].GetComponent<CanvasGroup>();
                if (_canvasGroups[i] == null)
                {
                    Debug.LogError($"Logo '{logos[i].name}' needs a CanvasGroup component.", logos[i]);
                    enabled = false;
                    return;
                }

                _canvasGroups[i].alpha = 0f;
                _canvasGroups[i].interactable = false;
                _canvasGroups[i].blocksRaycasts = false;
            }

            PlaySequence(this.GetCancellationTokenOnDestroy()).Forget();
        }

        private async UniTask PlaySequence(CancellationToken cancellationToken)
        {
            (int index, float duration)[] sequence =
            {
                (0, longDuration * 2f),
                (1, shortDuration),
                (0, shortDuration),
                (2, shortDuration),
                (0, shortDuration),
                (1, shortDuration),
                (0, shortDuration),
                (2, shortDuration),
                (0, longDuration),
            };

            float totalDuration = Mathf.Max(0f, fadeDuration);
            for (int i = 0; i < sequence.Length; i++)
            {
                totalDuration += Mathf.Max(0f, sequence[i].duration);
            }

            UniTask shrinking = ShrinkLogos(totalDuration, cancellationToken);

            for (int i = 0; i < sequence.Length; i++)
            {
                await ShowLogo(sequence[i].index, i == 0, cancellationToken);
                await Wait(sequence[i].duration, cancellationToken);
            }

            await shrinking;
            SceneManager.LoadScene(nextSceneName);
        }

        private async UniTask ShowLogo(int index, bool fadeIn, CancellationToken cancellationToken)
        {
            for (int i = 0; i < logos.Length; i++)
            {
                _canvasGroups[i].alpha = 0f;
            }

            CanvasGroup canvasGroup = _canvasGroups[index];
            if (fadeIn && fadeDuration > 0f)
            {
                await LMotion.Create(0f, 1f, fadeDuration)
                    .WithEase(Ease.OutQuad)
                    .WithScheduler(MotionScheduler.UpdateRealtime)
                    .BindToAlpha(canvasGroup)
                    .ToUniTask(cancellationToken);
            }

            canvasGroup.alpha = 1f;
        }

        private async UniTask ShrinkLogos(float duration, CancellationToken cancellationToken)
        {
            if (duration <= 0f)
            {
                SetLogoScale(finalLogoScale);
                return;
            }

            await LMotion.Create(1f, finalLogoScale, duration)
                .WithEase(Ease.Linear)
                .WithScheduler(MotionScheduler.UpdateRealtime)
                .Bind(SetLogoScale)
                .ToUniTask(cancellationToken);
        }

        private void SetLogoScale(float multiplier)
        {
            for (int i = 0; i < logos.Length; i++)
            {
                logos[i].transform.localScale = _baseLogoScales[i] * multiplier;
            }
        }

        private static UniTask Wait(float duration, CancellationToken cancellationToken)
        {
            if (duration <= 0f)
            {
                return UniTask.CompletedTask;
            }

            return UniTask.Delay(
                TimeSpan.FromSeconds(duration),
                ignoreTimeScale: true,
                cancellationToken: cancellationToken);
        }
    }
}
