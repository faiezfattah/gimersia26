using System.Collections.Generic;
using Alchemy.Inspector;
using Oneiric.Core.EventBus;
using Reflex.Attributes;

using UnityEngine;
using UnityEngine.Tilemaps;

namespace Gimersia.Feature.Occupancy
{
    public enum GridType
    {
        Overworld,
        Stage
    }
    [SourceGeneratorInjectable]
    public partial class OccupancyGrid : MonoBehaviour
    {
        OccupancyManager _manager;

        public Tilemap tilemap;
        public GridType gridType;
        public int OccupantCount => _occupants.Count;

        [ShowInInspector] Dictionary<Vector2Int, Occupiable> _occupancyGrid = new();
        [ShowInInspector] Dictionary<Vector2Int, Occupant> _occupants = new();

        [Inject]
        void Inject(OccupancyManager manager)
        {
            Debug.Log($"OccupancyGrid Injected with manager: {manager}");
            _manager = manager;
            _manager.AddGrid(this);
            DiscoverOccupiable();
        }
        void OnDestroy()
        {
            if (_manager != null) _manager.RemoveGrid(this);
        }
        [Button]
        void DiscoverOccupiable()
        {
            _occupancyGrid.Clear();
            foreach (var t in tilemap.GetComponentsInChildren<Occupiable>())
            {
                var pos = tilemap.WorldToCell(t.transform.position);
                _occupancyGrid[(Vector2Int)pos] = t;
                t.Inject(this);
            }
        }
        [Button]
        public void ClearOccupants()
        {
            foreach (var occupant in _occupants.Values)
            {
                occupant.Position = null;
                occupant.Grid = null;
            }
            _occupants.Clear();
        }

        /// <returns>return false if already occupied</returns>
        public bool TryOccupy(Occupant occupant, Vector2Int position)
        {
            if (_occupants.ContainsKey(position)){
                Debug.LogError($"OccupancyGrid: {position} is already occupied");
                return false;
            }

            _occupants[position] = occupant;
            occupant.transform.SetParent(tilemap.transform, false);
            occupant.transform.position = tilemap.GetCellCenterWorld((Vector3Int)position);

            occupant.Position = position;
            occupant.Grid = this;

            EventBus.Raise(new OccupyEvent(this, occupant));
            return true;
        }
        public bool TryOccupy(Occupant occupant, Occupiable occupiable)
        {
            var cell = tilemap.WorldToCell(occupiable.transform.position);
            return TryOccupy(occupant, (Vector2Int)cell);
        }
        public bool TryVacate(Occupant occupant)
        {
            if (!occupant.Position.HasValue) return false;
            var pos = occupant.Position.Value;
            if (!_occupants.TryGetValue(pos, out var current) || current != occupant) return false;

            _occupants.Remove(pos);
            occupant.Position = null;
            
            if (occupant.Grid == this) occupant.Grid = null;

            Debug.Assert(_occupants.ContainsKey(pos) == false, $"Occupant {occupant.name} was not removed from the grid {name}.");
            EventBus.Raise(new UnoccupyEvent(this, occupant));
            return true;
        }
        public bool IsVacant(Vector2Int position)
        {
            return !_occupants.ContainsKey(position);
        }
        public bool TryGetVacantTiles(List<Vector2Int> into)
        {
            var hasVacant = false;
            foreach (var kvp in _occupancyGrid)
            {
                if (!_occupants.ContainsKey(kvp.Key))
                {
                    into.Add(kvp.Key);
                    hasVacant = true;
                }
            }
            
            return hasVacant;
        }

        public bool IsOccupied(Vector2Int position)
        {
            return _occupancyGrid.TryGetValue(position, out var tile) && _occupants.ContainsKey(position);
        }
        public bool TryGetTileAt(Vector2Int position, out Occupiable occupiable)
        {
            return _occupancyGrid.TryGetValue(position, out occupiable);
        }
        public bool TryGetOccupantAt(Vector2Int position, out Occupant occupant)
        {
            return _occupants.TryGetValue(position, out occupant);
        }

        /// <returns>true if there is a violation</returns>
        public bool GetViolations(List<Violation> into)
        {
            var hasViolation = false;

            foreach (var occupant in _occupants.Values)
            {
                hasViolation |= GetViolations(occupant, into);
            }
            return hasViolation;
        }
        public bool GetViolations(Occupant occupant, List<Violation> into)
        {
            if (!occupant.Position.HasValue) return false;
            var cell = occupant.Position.Value;
            return GetViolationsAt(occupant, cell, null, into);
        }

        public bool TryGetSimulatedViolations(
            Occupant occupant,
            Occupiable destination,
            List<Violation> into,
            OccupancyGrid swappedSourceGrid = null,
            Vector2Int? swappedSourcePosition = null)
        {
            if (occupant == null || destination == null || destination.Grid != this)
                return false;

            var simulatedPosition = (Vector2Int)tilemap.WorldToCell(destination.transform.position);
            if (!_occupancyGrid.TryGetValue(simulatedPosition, out var occupiable) ||
                occupiable != destination)
                return false;

            Occupant swappedOccupant = null;
            Vector2Int? swappedCell = null;
            if (_occupants.TryGetValue(simulatedPosition, out var occupantAtDestination) &&
                occupantAtDestination != occupant &&
                swappedSourceGrid == this &&
                swappedSourcePosition.HasValue)
            {
                swappedOccupant = occupantAtDestination;
                swappedCell = swappedSourcePosition.Value;
            }

            return GetViolationsAt(occupant, simulatedPosition, occupant, into, swappedOccupant, swappedCell);
        }

        bool GetViolationsAt(
            Occupant occupant,
            Vector2Int cell,
            Occupant simulatedOccupant,
            List<Violation> into,
            Occupant swappedOccupant = null,
            Vector2Int? swappedCell = null)
        {
            var hasViolation = false;

            foreach (var rule in occupant.Rules)
            {
                var offenders = new List<Vector2Int>();
                var ruleFulfilled = false;

                foreach (var scopedCell in GetCellInScope(cell, rule.Scope, rule.Extent))
                {
                    var (entity, tile) = ResolveSubjectFlags(rule.Subject, scopedCell, simulatedOccupant, cell, swappedOccupant, swappedCell);

                    var entityMatch = (entity & rule.TargetEntity) != 0;
                    var tileMatch = (tile & rule.TargetTile) != 0;
                    var anyMatch = entityMatch || tileMatch;

                    switch (rule.Polarity, anyMatch)
                    {
                        case (Polarity.Require, false):
                            offenders.Add(scopedCell);
                            break;
                        case (Polarity.Require, true):
                            offenders.Clear();
                            ruleFulfilled = true;
                            break;
                        case (Polarity.Avoid, true):
                            offenders.Add(scopedCell);
                            break;
                        default:
                            break;
                    }
                }
                if (ruleFulfilled) break;

                if (offenders.Count > 0)
                {
                    into.Add(new Violation(cell, occupant, rule, offenders));
                    hasViolation = true;
                }
            }
            return hasViolation;
        }

        (EntityTraitFlags, TileTraitFlags) ResolveSubjectFlags(
            Subject subject,
            Vector2Int cell,
            Occupant simulatedOccupant,
            Vector2Int simulatedPosition,
            Occupant swappedOccupant,
            Vector2Int? swappedCell)
        {
            EntityTraitFlags entity = 0;
            TileTraitFlags tile = 0;

            if ((subject & Subject.Entity) != 0)
            {
                if (simulatedOccupant != null && cell == simulatedPosition)
                {
                    entity = simulatedOccupant.Traits;
                }
                else if (swappedOccupant != null && swappedCell.HasValue && cell == swappedCell.Value)
                {
                    entity = swappedOccupant.Traits;
                }
                else if (_occupants.TryGetValue(cell, out var occupant))
                {
                    if (simulatedOccupant == null || occupant != simulatedOccupant)
                        entity = occupant.Traits;
                }
            }
            if ((subject & Subject.Tile) != 0 && _occupancyGrid.TryGetValue(cell, out var t))
                tile = t.Traits;

            if (subject == 0) throw new System.ArgumentException($"Unrecognized subject: {subject}");

            return (entity, tile);
        }

        IEnumerable<Vector2Int> GetCellInScope(Vector2Int origin, Scope scope, int extent)
        {
            switch (scope)
            {
                case Scope.Self:
                    yield return origin;
                    break;
                case Scope.Surrounding:
                    for (int x = -extent; x <= extent; x++)
                    {
                        for (int y = -extent; y <= extent; y++)
                        {
                            if (x == 0 && y == 0) continue;
                            yield return origin + new Vector2Int(x, y);
                        }
                    }
                    break;
                case Scope.Adjacent:
                    for (int i = -extent; i <= extent; i++)
                    {
                        if (i == 0) continue;
                        yield return origin + new Vector2Int(i, 0);
                        yield return origin + new Vector2Int(0, i);
                    }
                    break;
                case Scope.Column:
                    for (int y = -extent; y <= extent; y++)
                    {
                        if (y == 0) continue;
                        yield return origin + new Vector2Int(0, y);
                    }
                    break;
                case Scope.Row:
                    for (int x = -extent; x <= extent; x++)
                    {
                        if (x == 0) continue;
                        yield return origin + new Vector2Int(x, 0);
                    }
                    break;
                default:
                    throw new System.Exception("not yet supported scope: " + scope);
            }
        }
        public void ShowDroppableTiles()
        {
            foreach (var occupiable in _occupancyGrid.Keys)
            {
                if (IsVacant(occupiable))
                    _occupancyGrid[occupiable].ShowAvailableMarker();
                else
                    _occupancyGrid[occupiable].HideAvailableMarker();
            }
        }
        public void HideDroppableTiles()
        {
            foreach (var occupiable in _occupancyGrid.Keys)
            {
                _occupancyGrid[occupiable].HideAvailableMarker();
            }
        }
        public void ShowViolatedTiles(List<Violation> violations)
        {
            HideViolatedTiles();
            foreach (var v in violations)
            {
                foreach (var offender in v.Offenders)
                {
                    if (!_occupancyGrid.TryGetValue(offender, out var occupiable))
                        continue;
                    occupiable.ShowViolatedMarker();
                    Debug.Log($"Violation at {v.Cell} for occupant {v.Occupant.name} due to rule {v.Rule}");         
                }
            }
        }
        public void HideViolatedTiles()
        {
            foreach (var occupiable in _occupancyGrid.Keys)
            {
                _occupancyGrid[occupiable].HideViolatedMarker();
            }
        }
        public void ShowHintTilesFor(Occupant occupant, Vector2Int origin)
        {
            HideHintTiles();
            foreach (var r in occupant.Rules)
            {
                foreach (var cell in GetCellInScope(origin, r.Scope, r.Extent))
                {
                    if (_occupancyGrid.TryGetValue(cell, out var occupiable))
                    {
                        occupiable.ShowHintMarker();
                    }
                }
            }
        }
        public void GetOccupants(List<Occupant> into)
        {
            foreach (var occupant in _occupants.Values)
            {
                into.Add(occupant);
            }
        }
        public void HideHintTiles()
        {
            foreach (var occupiable in _occupancyGrid.Keys)
            {
                _occupancyGrid[occupiable].HideHintMarker();
            }
        }
        public void HideAllMarkers()
        {
            foreach (var occupiable in _occupancyGrid.Values)
            {
                occupiable.HideAllMarkers();
            }
        }
        public void Dump()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kvp in _occupancyGrid)
            {
                sb.AppendLine($"{kvp.Key} -> {kvp.Value}");
            }
            Debug.Log(sb.ToString());
        }
        public int TileCount => _occupancyGrid.Count;
    }
}
