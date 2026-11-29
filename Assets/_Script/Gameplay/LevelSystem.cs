using Cysharp.Threading.Tasks;
using Gimersia.Core;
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

        public void Submit()
        {
            if (!Judge()) return;

            NextLevel().Forget(); ;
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
        public async UniTask StartLevel()
        {
            _input.Main.MouseInput.Disable();
            var data = _levelDatas[_currentLevelIndex];
            _hud.Hide();
            _hud.UpdateLevel(data);

            _overworld = Instantiate(data.OverworldPrefab);
            GameObjectInjector.InjectRecursive(_overworld.gameObject, _diContainer);
            _overworld.transform.position = Vector3.zero;

            _currentBus = Instantiate(data.BusPrefab);
            _currentBus.transform.position = new Vector3(_currentBus.transform.position.x, 0, _currentBus.transform.position.z);
            GameObjectInjector.InjectRecursive(_currentBus.gameObject, _diContainer);

            _spawner.Spawn(_overworld, data);

            await _cutscene.PlayIntro(_currentBus, data.DialogueCommands);
            await _cutscene.RunDialogueCommand(data.DialogueCommands);

            _cutscene.EndIntro();
            _hud.Show();
            _input.Main.MouseInput.Enable();
        }

        public async UniTaskVoid NextLevel()
        {
            // grade

            await _currentBus.AnimateOut();

            // recap
            var data = _levelDatas[_currentLevelIndex];
            var occupantCount = _judge.GetOccupantCount(GridType.Stage);
            var target = data.TargetAnimalCount;
            var rating = (float)occupantCount / target;

            _screens.ShowScreen("Recap", new RecapScreen.RecapScreenData
            {
                Score = occupantCount,
                Target = target,
                Rating = rating,
                BusIcon = data.BusIcon,
            }).Forget();

            // cleanup
            await UniTask.Delay(500);
            Destroy(_currentBus.gameObject);
            Destroy(_overworld.gameObject);
            
            var result = await RecapScreen.ResultSource.Task;


            if (result == RecapScreen.RecapResult.Continue) _currentLevelIndex++; // only add when we continue

            await _screens.HideCurrent();

            if (_currentLevelIndex < _levelDatas.Length)
            {
                StartLevel().Forget();
                return;
            }
            
            await _screens.ShowScreen("Win");
        }
    }
}
