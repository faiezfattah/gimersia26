using Alchemy.Inspector;
using Cysharp.Threading.Tasks;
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
            // bus jalan
            await LMotion
                .Create(FromY, 0f, duration)
                .WithEase(EaseIn)
                .BindToPositionY(transform)
                .AddTo(this);
            // bus stop
        }
        [Button]
        public UniTask AnimateOut()
        {
            return LMotion
                .Create(0f, ToY, duration)
                .WithEase(EaseOut)
                .BindToPositionY(transform)
                .AddTo(this)
                .ToUniTask();
        }
    }
}
