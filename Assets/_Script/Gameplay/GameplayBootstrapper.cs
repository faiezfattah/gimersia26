using UnityEngine;
using Gimersia.Gameplay;
using Reflex.Attributes;

public class GameplayBootstrapper : MonoBehaviour {
    [Inject] LevelSystem _levelSystem;
    void Start() {
        _levelSystem.FirstExperience().Forget();
    }
}