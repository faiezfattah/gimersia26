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
        Screens _current;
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
            if (_current == screen) return;

            var previous = _current;
            _current = screen;
            _currentData = data;
            ResetToken();

            if (previous != null) previous.Hide(_cts.Token, _currentData).Forget();
            screen.Show(_cts.Token, _currentData).Forget();
        }
        [Button]
        public async UniTask HideCurrent()
        {
            if (_current == null) return;
            ResetToken();
            await _current.Hide(_cts.Token, _currentData);
            _current = null;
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
