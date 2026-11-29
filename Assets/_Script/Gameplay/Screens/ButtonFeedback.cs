using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace Gimersia.Gameplay.Screen
{
    public class ButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public UnityEvent onHoverEnter;
        public UnityEvent onHoverExit;

        public void OnPointerEnter(PointerEventData eventData)
        {
            onHoverEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            onHoverExit?.Invoke();
        }

        public UniTask Show(float duration = 0.3f)
        {
            return LMotion
                .Create(Vector3.zero, Vector3.one, duration)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(transform)
                .ToUniTask();
        }
        public UniTask Hide(float duration = 0.3f)
        {
            return LMotion
                .Create(Vector3.one, Vector3.zero, duration)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(transform)
                .ToUniTask();
        }
    }
}
