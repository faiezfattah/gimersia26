using System.Collections.Generic;
using Alchemy.Inspector;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

namespace Gimersia.Gameplay.Screen
{
    public class TitleLettersPopIn : MonoBehaviour
    {
        [SerializeField] private float duration = 0.35f;
        [SerializeField] private float letterDelay = 0.08f;
        [SerializeField] private Ease ease = Ease.OutBack;
        public float letterScale = 0.23f;
        private readonly List<MotionHandle> _handles = new();
        public Transform[] letters;

//         private void Awake()
//         {
//             int count = transform.childCount;
//             _targetScales = new Vector3[count];
// 
//             for (int i = 0; i < count; i++)
//             {
//                 letters[i] = transform.GetChild(i);
//                 _targetScales[i] = letters[i].localScale;
//             }
//         }
        private void OnDisable()
        {
            CancelAnimations();
        }
        [Button]
        public UniTask Play()
        {
            CancelAnimations();
            MotionHandle handle = MotionHandle.None;
            for (int i = 0; i < letters.Length; i++)
            {
                Transform letter = letters[i];
                letter.localScale = Vector3.zero;

                handle = LMotion.Create(Vector3.zero, Vector3.one * letterScale, duration)
                    .WithDelay(i * letterDelay)
                    .WithEase(ease)
                    .BindToLocalScale(letter);

                _handles.Add(handle);
            }

            return handle.ToUniTask();
        }

        private void CancelAnimations()
        {
            foreach (MotionHandle handle in _handles)
            {
                if (handle.IsActive())
                {
                    handle.TryCancel();
                }
            }

            _handles.Clear();
        }
    }
}
