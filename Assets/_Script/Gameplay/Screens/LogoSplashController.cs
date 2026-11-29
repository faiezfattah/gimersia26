using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gimersia.Gameplay.Screen
{
    public class LogoSplashController : MonoBehaviour
    {
        [SerializeField] private Image logoImage;
        [SerializeField] private Sprite[] logoSprites;
        [SerializeField] private float fadeDuration = 0.2f;
        [SerializeField] private float longDuration = 1.1f;
        [SerializeField] private float shortDuration = 0.25f;
        [SerializeField, Range(0.5f, 1f)] private float finalLogoScale = 0.6f;
        [SerializeField] private string nextSceneName = "MainMenu";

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
            logoImage.sprite = logoSprites[index];

            if (fadeIn && fadeDuration > 0f)
            {
                SetImageAlpha(0f);
                await LMotion.Create(0f, 1f, fadeDuration)
                    .WithEase(Ease.OutQuad)
                    .WithScheduler(MotionScheduler.UpdateRealtime)
                    .Bind(SetImageAlpha)
                    .ToUniTask(cancellationToken);
            }

            SetImageAlpha(1f);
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
