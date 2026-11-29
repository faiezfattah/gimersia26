using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using Gimersia.Feature.Occupancy;
using Gimersia.Gameplay;
using Oneiric.Core.EventBus;
using UnityEngine;

namespace Gimersia.Core
{
    public sealed class FMODAudioSystem : MonoBehaviour
    {
        static readonly HashSet<string> Warnings = new();

        [Serializable]
        public sealed class AnimalDialogueSet
        {
            public string AnimalId;
            public EventReference[] Variations;
        }

        [Header("Music")]
        [SerializeField] EventReference backgroundMusic;

        [Header("SFX")]
        [SerializeField] EventReference dropOnGrass;
        [SerializeField] EventReference dropOnWater;
        [SerializeField] EventReference dropOnBus;
        [SerializeField] EventReference pickup;
        [SerializeField] EventReference busStop;
        [SerializeField] EventReference busDriving;
        [SerializeField] EventReference submitSuccess;
        [SerializeField] EventReference submitFail;
        [SerializeField] EventReference buttonClick;
        [SerializeField] EventReference buttonHover;
        [SerializeField] EventReference progressCheckpoint;
        [SerializeField] AnimalDialogueSet[] animalDialogueSets;
        [SerializeField, Min(1f)] float progressPitchMaximum = 1.5f;

        static FMODAudioSystem _instance;
        public static FMODAudioSystem Instance => _instance;

        EventInstance _musicInstance;
        EventInstance _busDrivingInstance;
        IDisposable _dropBinding;
        bool _ownsMusicInstance;
        bool _ownsBusDrivingInstance;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable()
        {
            if (_instance != this)
                return;

            _dropBinding = EventBus.Bind<EntityDropEvent>(OnEntityDropped);
        }

        void Start()
        {
            if (_instance != this)
                return;

            StartBackgroundMusic();
        }

        void OnDisable()
        {
            _dropBinding?.Dispose();
            _dropBinding = null;
        }

        void OnDestroy()
        {
            StopBusDriving();

            if (_ownsMusicInstance)
            {
                _musicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                _musicInstance.release();
                _ownsMusicInstance = false;
            }

            if (_instance == this)
                _instance = null;
        }

        void StartBackgroundMusic()
        {
            if (backgroundMusic.IsNull)
            {
                WarnOnce(nameof(backgroundMusic), "FMOD background music event is not assigned.");
                return;
            }

            try
            {
                _musicInstance = RuntimeManager.CreateInstance(backgroundMusic);
                var result = _musicInstance.start();
                if (result != FMOD.RESULT.OK)
                {
                    Debug.LogError($"Could not start FMOD background music: {result}.", this);
                    _musicInstance.release();
                    return;
                }

                _ownsMusicInstance = true;
            }
            catch (EventNotFoundException exception)
            {
                Debug.LogError($"FMOD background music event is unavailable: {exception.Message}", this);
            }
        }

        void OnEntityDropped(EntityDropEvent dropEvent)
        {
            if (!dropEvent.Accepted || dropEvent.Destination == null)
                return;

            var traits = dropEvent.Destination.Traits;
            if ((traits & TileTraitFlags.Water) != 0)
            {
                PlayOneShot(dropOnWater, dropEvent.WorldPosition, nameof(dropOnWater));
            }
            else if ((traits & TileTraitFlags.Sitting) != 0)
            {
                PlayOneShot(dropOnBus, dropEvent.WorldPosition, nameof(dropOnBus));
            }
            else if ((traits & TileTraitFlags.Land) != 0)
            {
                PlayOneShot(dropOnGrass, dropEvent.WorldPosition, nameof(dropOnGrass));
            }
            else
            {
                WarnOnce($"drop:{traits}", $"No drop SFX mapping for tile traits '{traits}'.");
            }
        }

        static void WarnOnce(string key, string message)
        {
            if (Warnings.Add(key))
                Debug.LogWarning(message);
        }

        void PlayOneShot(EventReference eventReference, Vector3 position, string eventName)
        {
            if (eventReference.IsNull)
            {
                WarnOnce(eventName, $"FMOD event '{eventName}' is not assigned.");
                return;
            }

            RuntimeManager.PlayOneShot(eventReference, position);
        }

        public void PlayPickup()
        {
            PlayOneShot(pickup, Vector3.zero, nameof(pickup));
        }

        public void PlayPickupAt(Vector3 position)
        {
            PlayOneShot(pickup, position, nameof(pickup));
        }

        public void PlayAnimalDialogue(string animalId)
        {
            if (animalDialogueSets == null)
            {
                WarnOnce(nameof(animalDialogueSets), "No animal dialogue sets are configured.");
                return;
            }

            foreach (var set in animalDialogueSets)
            {
                if (set == null || !string.Equals(set.AnimalId, animalId, StringComparison.OrdinalIgnoreCase))
                    continue;

                PlayRandomDialogueVariation(set);
                return;
            }

            WarnOnce($"animal:{animalId}", $"No FMOD dialogue set is configured for animal '{animalId}'.");
        }

        void PlayRandomDialogueVariation(AnimalDialogueSet set)
        {
            if (set.Variations == null || set.Variations.Length == 0)
            {
                WarnOnce($"animal:{set.AnimalId}", $"No dialogue variations are configured for '{set.AnimalId}'.");
                return;
            }

            int availableCount = 0;
            foreach (var variation in set.Variations)
            {
                if (!variation.IsNull)
                    availableCount++;
            }

            if (availableCount == 0)
            {
                WarnOnce($"animal:{set.AnimalId}", $"No dialogue variations are assigned for '{set.AnimalId}'.");
                return;
            }

            int selectedIndex = UnityEngine.Random.Range(0, availableCount);
            foreach (var variation in set.Variations)
            {
                if (variation.IsNull)
                    continue;

                if (selectedIndex-- == 0)
                {
                    PlayOneShot(variation, Vector3.zero, $"dialogue:{set.AnimalId}");
                    return;
                }
            }
        }

        public void PlayBusDriving()
        {
            if (_ownsBusDrivingInstance)
                return;

            if (busDriving.IsNull)
            {
                WarnOnce(nameof(busDriving), "FMOD bus driving event is not assigned.");
                return;
            }

            try
            {
                _busDrivingInstance = RuntimeManager.CreateInstance(busDriving);
                var result = _busDrivingInstance.start();
                if (result != FMOD.RESULT.OK)
                {
                    Debug.LogError($"Could not start FMOD bus driving event: {result}.", this);
                    _busDrivingInstance.release();
                    _busDrivingInstance = default;
                    return;
                }

                _ownsBusDrivingInstance = true;
            }
            catch (EventNotFoundException exception)
            {
                Debug.LogError($"FMOD bus driving event is unavailable: {exception.Message}", this);
            }
        }

        public void StopBusDriving()
        {
            if (!_ownsBusDrivingInstance)
                return;

            var result = _busDrivingInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            if (result != FMOD.RESULT.OK)
                Debug.LogError($"Could not stop FMOD bus driving event: {result}.", this);

            result = _busDrivingInstance.release();
            if (result != FMOD.RESULT.OK)
                Debug.LogError($"Could not release FMOD bus driving event: {result}.", this);

            _busDrivingInstance = default;
            _ownsBusDrivingInstance = false;
        }

        public void PlayBusStop()
        {
            PlayOneShot(busStop, Vector3.zero, nameof(busStop));
        }

        public void PlaySubmitSuccess()
        {
            PlayOneShot(submitSuccess, Vector3.zero, nameof(submitSuccess));
        }

        public void PlaySubmitFail()
        {
            PlayOneShot(submitFail, Vector3.zero, nameof(submitFail));
        }

        public void PlayProgressCheckpoint(float progress)
        {
            if (progressCheckpoint.IsNull)
            {
                WarnOnce(nameof(progressCheckpoint), "FMOD progress checkpoint event is not assigned.");
                return;
            }

            float pitch = Mathf.Lerp(1f, progressPitchMaximum, Mathf.Clamp01(progress));
            try
            {
                var instance = RuntimeManager.CreateInstance(progressCheckpoint);
                var result = instance.setPitch(pitch);
                if (result == FMOD.RESULT.OK)
                {
                    result = instance.start();
                }

                if (result != FMOD.RESULT.OK)
                    Debug.LogError($"Could not play FMOD progress checkpoint: {result}.", this);

                instance.release();
            }
            catch (EventNotFoundException exception)
            {
                Debug.LogError($"FMOD progress checkpoint event is unavailable: {exception.Message}", this);
            }
        }

        public void PlayDropOnGrass()
        {
            PlayOneShot(dropOnGrass, Vector3.zero, nameof(dropOnGrass));
        }

        public void PlayDropOnWater()
        {
            PlayOneShot(dropOnWater, Vector3.zero, nameof(dropOnWater));
        }

        public void PlayDropOnBus()
        {
            PlayOneShot(dropOnBus, Vector3.zero, nameof(dropOnBus));
        }

        public void PlayButtonClick()
        {
            PlayOneShot(buttonClick, Vector3.zero, nameof(buttonClick));
        }

        public void PlayButtonHover()
        {
            PlayOneShot(buttonHover, Vector3.zero, nameof(buttonHover));
        }
    }
}
