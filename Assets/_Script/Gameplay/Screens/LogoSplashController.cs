using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gimersia.Gameplay.Screen
{
    public class LogoSplashController : MonoBehaviour
    {
        [SerializeField] private Image logoImage;
        [SerializeField] private Sprite[] logoSprites;
        [SerializeField] private float fadeDuration = 0.8f;
        [SerializeField] private float longDuration = 1.1f;
        [SerializeField] private float shortDuration = 0.25f;
        [SerializeField, Range(0.5f, 1f)] private float finalLogoScale = 0.6f;
        [SerializeField] private string nextSceneName = "MainMenu";

        private const float IntroScaleMultiplier = 1.15f;

        private Vector3 _baseLogoScale;

        private void Start()
        {
            if (logoImage == null)
            {
                Debug.LogError("LogoSplashController requires an Image component.", this);
                enabled = false;
                return;
            }

            if (logoSprites == null || logoSprites.Length < 3)
            {
                Debug.LogError("LogoSplashController requires at least 3 logo Sprites.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < logoSprites.Length; i++)
            {
                if (logoSprites[i] == null)
                {
                    Debug.LogError($"Logo Sprite at index {i} is not assigned.", this);
                    enabled = false;
                    return;
                }
            }

            _baseLogoScale = logoImage.transform.localScale;
            SetImageAlpha(0f);
            PlaySequence(this.GetCancellationTokenOnDestroy()).Forget();
        }

        private async UniTask PlaySequence(CancellationToken cancellationToken)
        {
            await RevealFirstLogo(cancellationToken);

            int[] fastSequence = { 0, 1, 2, 0, 1, 2 };
            float totalDuration = Mathf.Max(0f, longDuration) * 2f
                + Mathf.Max(0f, shortDuration) * fastSequence.Length;

            UniTask shrinking = ShrinkLogos(totalDuration, cancellationToken);

            ShowLogo(1);
            await Wait(longDuration, cancellationToken);

            ShowLogo(2);
            await Wait(longDuration, cancellationToken);

            for (int i = 0; i < fastSequence.Length; i++)
            {
                ShowLogo(fastSequence[i]);
                await Wait(shortDuration, cancellationToken);
            }

            await shrinking;
            SceneManager.LoadScene(nextSceneName);
        }

        private async UniTask RevealFirstLogo(CancellationToken cancellationToken)
        {
            logoImage.sprite = logoSprites[0];
            SetImageAlpha(0f);
            SetLogoScale(IntroScaleMultiplier);

            if (fadeDuration > 0f)
            {
                await LMotion.Create(0f, 1f, fadeDuration)
                    .WithEase(Ease.InOutSine)
                    .WithScheduler(MotionScheduler.UpdateRealtime)
                    .Bind(SetRevealProgress)
                    .ToUniTask(cancellationToken);
            }

            SetRevealProgress(1f);
        }

        private void ShowLogo(int index)
        {
            logoImage.sprite = logoSprites[index];
            SetImageAlpha(1f);
        }

        private void SetRevealProgress(float progress)
        {
            SetImageAlpha(progress);
            SetLogoScale(Mathf.Lerp(IntroScaleMultiplier, 1f, progress));
        }

        private async UniTask ShrinkLogos(float duration, CancellationToken cancellationToken)
        {
            if (duration <= 0f)
            {
                SetLogoScale(finalLogoScale);
                return;
            }

            await LMotion.Create(1f, finalLogoScale, duration)
                .WithEase(Ease.InOutSine)
                .WithScheduler(MotionScheduler.UpdateRealtime)
                .Bind(SetLogoScale)
                .ToUniTask(cancellationToken);
        }

        private void SetLogoScale(float multiplier)
        {
            logoImage.transform.localScale = _baseLogoScale * multiplier;
        }

        private void SetImageAlpha(float alpha)
        {
            Color color = logoImage.color;
            color.a = alpha;
            logoImage.color = color;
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
