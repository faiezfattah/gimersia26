using Cysharp.Threading.Tasks;
using Gimersia.Core;
using Gimersia.Feature.Blackbar;
using Gimersia.Feature.Occupancy;
using Gimersia.Feature.Screens;
using Reflex.Attributes;
using Reflex.Core;
using Reflex.Injectors;
using UnityEngine;

using static UnityEngine.Object;

namespace Gimersia.Gameplay
{
    [SourceGeneratorInjectable]
    public partial class LevelSystem
    {
        [Inject] InputMap _input;
        [Inject] OccupancyManager _judge;
        [Inject] LevelData[] _levelDatas;
        [Inject] Container _diContainer;
        [Inject] ScreenManager _screens;
        [Inject] CutsceneSystem _cutscene;
        [Inject] HUDManager _hud;
        int _currentLevelIndex = 0;

        CarAnimation _currentBus;
        OccupancyGrid _overworld;
        EntitySpawner _spawner = new();

        public async UniTaskVoid FirstExperience()
        {
            _input.Main.MouseInput.Disable();
            Debug.Log("first experience triggered");
            var data = _levelDatas[_currentLevelIndex];

            _hud.UpdateLevel(data);
            _hud.Hide();

            LoadOverworld(data);

            _screens.ShowScreen("MainMenu").Forget();

            var hasError = await MainMenuScreen.PlayButton.Task.SuppressCancellationThrow();
            if (hasError) return;

            await _screens.HideCurrent();
            await BeginLevel(data, playIntroCutscene: true);
        }

        public void Submit()
        {
            var audioSystem = FMODAudioSystem.Instance;
            var succeeded = Judge();
            if (audioSystem == null)
                Debug.LogError($"{nameof(LevelSystem)} requires an active {nameof(FMODAudioSystem)}.");
            else if (succeeded)
                audioSystem.PlaySubmitSuccess();
            else
                audioSystem.PlaySubmitFail();

            if (!succeeded) return;

            NextLevel().Forget();
        }
        
        public bool Judge()
        {
            var hasViolation = _judge.HasViolations();

            Debug.Log($"Level {_currentLevelIndex} hasViolation: {hasViolation}");
            if (hasViolation)
            {
                foreach (var violation in _judge.GetViolations())
                {
                    Debug.Log($"Violation: {violation.Rule.ErrorDialogue} for {violation.Cell}");
                }
            }
            return !hasViolation;
        }

        void LoadOverworld(LevelData data)
        {
            _overworld = Instantiate(data.OverworldPrefab);
            GameObjectInjector.InjectRecursive(_overworld.gameObject, _diContainer);
            _overworld.transform.position = Vector3.zero;
        }
        
        void LoadBus(LevelData data)
        {
            _currentBus = Instantiate(data.BusPrefab);
            _currentBus.transform.position = new Vector3(_currentBus.transform.position.x, 0, _currentBus.transform.position.z);
            GameObjectInjector.InjectRecursive(_currentBus.gameObject, _diContainer);
        }

        async UniTask BeginLevel(LevelData data, bool playIntroCutscene)
        {
            LoadBus(data);

            _spawner.Spawn(_overworld, data);

            if (playIntroCutscene)
            {
                await _cutscene.PlayIntro(_currentBus, data.DialogueCommands);
                await _cutscene.RunDialogueCommand(data.DialogueCommands);
                _cutscene.EndIntro();
            }
            else
            {
                await _currentBus.AnimateIn();
                await _cutscene.RunDialogueCommand(data.DialogueCommands);
            }

            _hud.Show();
            _input.Main.MouseInput.Enable();
        }

        async UniTaskVoid NextLevel()
        {

            var data = _levelDatas[_currentLevelIndex];
            var occupantCount = _judge.GetOccupantCount(GridType.Stage);
            var target = data.TargetAnimalCount;
            var rating = (float)occupantCount / target;

            await UniTask.WhenAll(
                _currentBus.AnimateOut(),
                _screens.ShowScreen("Recap", new RecapScreen.RecapScreenData
                {
                    Score = occupantCount,
                    Target = target,
                    Rating = rating,
                    BusIcon = data.BusIcon,
                })
            );

            // cleanup
            Destroy(_currentBus.gameObject);
            Destroy(_overworld.gameObject);

            var result = await RecapScreen.ResultSource.Task;

            if (result == RecapScreen.RecapResult.Continue) _currentLevelIndex++; // only add when we continue

            if (_currentLevelIndex < _levelDatas.Length)
            {
                _input.Main.MouseInput.Disable();
    
                _hud.Hide().Forget();
                _hud.UpdateLevel(data);

                LoadOverworld(data);

                await UniTask.Delay(500);

                _screens.HideCurrent().Forget();
                BeginLevel(data, playIntroCutscene: true).Forget();
                return;
            }
            
            await _screens.HideCurrent();
            await _screens.ShowScreen("Win");
        }
    }
}
