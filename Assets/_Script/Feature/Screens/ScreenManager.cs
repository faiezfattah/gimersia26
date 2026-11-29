using System.Threading;
using Alchemy.Inspector;
using Cysharp.Threading.Tasks;
using UnityEngine;
namespace Gimersia.Feature.Screens
{
    public class ScreenManager : MonoBehaviour
    {
        public Screens[] Screens;
        CancellationTokenSource _cts;
        public Screens Current { get; private set; }
        object _currentData;
        [Button]
        public async UniTask ShowScreen(string screenName, object data = null)
        {
            foreach (var screen in Screens)
            {
                if (screen.name == screenName)
                {
                    await ShowScreen(screen, data);
                    return;
                }
            }

            Debug.LogError($"Screen with name {screenName} not found.", this);
        }
        public async UniTask ShowScreen(Screens screen, object data = null)
        {
            if (Current == screen) return;

            var previous = Current;
            Current = screen;
            _currentData = data;
            ResetToken();

            if (previous != null) previous.Hide(_cts.Token, _currentData).Forget();
            screen.Show(_cts.Token, _currentData).Forget();
        }
        [Button]
        public async UniTask HideCurrent()
        {
            if (Current == null) return;
            ResetToken();
            await Current.Hide(_cts.Token, _currentData);
            Current = null;
        }

        void ResetToken()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new();
        }

        void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}
