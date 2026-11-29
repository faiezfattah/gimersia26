using Alchemy.Inspector;
using Cysharp.Threading.Tasks;
using Gimersia.Core;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

namespace Gimersia.Gameplay {
    public class CarAnimation : MonoBehaviour {
        public float FromY;
        public Ease EaseIn = Ease.InCubic;
        public float ToY;
        public Ease EaseOut = Ease.OutCubic;
        public float duration = 1f;

        [Button]
        public async UniTask AnimateIn()
        {
            var audioSystem = FMODAudioSystem.Instance;
            if (audioSystem == null)
                Debug.LogError($"{nameof(CarAnimation)} requires an active {nameof(FMODAudioSystem)}.", this);

            audioSystem?.PlayBusStop();

            await LMotion
                .Create(FromY, 0f, duration)
                .WithEase(EaseIn)
                .BindToPositionY(transform)
                .AddTo(this)
                .ToUniTask();
        }

        [Button]
        public async UniTask AnimateOut()
        {
            var audioSystem = FMODAudioSystem.Instance;
            if (audioSystem == null)
                Debug.LogError($"{nameof(CarAnimation)} requires an active {nameof(FMODAudioSystem)}.", this);
            else
                audioSystem.PlayBusDriving();

            await LMotion
                .Create(0f, ToY, duration)
                .WithEase(EaseOut)
                .BindToPositionY(transform)
                .AddTo(this)
                .ToUniTask();
        }
    }
}
