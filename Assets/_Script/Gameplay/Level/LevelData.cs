using System;
using System.Collections.Generic;
using Gimersia.Feature.Occupancy;
using UnityEngine;

namespace Gimersia.Gameplay
{
    [CreateAssetMenu(fileName = "LevelData", menuName = "Gimersia/LevelData", order = 1)]
    public class LevelData : ScriptableObject
    {
        public CarAnimation BusPrefab;
        public Sprite BusIcon;
        public OccupancyGrid OverworldPrefab;
        public List<EntitySpawnEntry> EntitiesPrefabs;
        public string[] DialogueCommands;
        public int TargetAnimalCount;
    }

    [Serializable]
    public struct EntitySpawnEntry
    {
        public string Id;
        public Entity EntityPrefab;
        public Rule[] AddedRules;
    }
}
