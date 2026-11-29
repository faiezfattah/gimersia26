using System.Collections.Generic;
using Gimersia.Feature.DragAndDrop;
using Gimersia.Feature.Occupancy;
using Reflex.Attributes;
using UnityEngine;
using UnityEngine.Pool;

namespace Gimersia.Gameplay
{
    [SourceGeneratorInjectable]
    public partial class GameplayInteractionCoordinator
    {
        [Inject] HUDManager _hud;
        [Inject] DialogueSystem _dialogueSystem;
        [Inject] OccupancyManager _occupancyManager;
        [Inject] LevelSystem _levelSystem;
        [Inject] HoverPointer _pointer;
        readonly HashSet<Transform> _activeDialogueTargets = new();
        readonly HashSet<Occupant> _interactedOccupants = new();

        public void OnPickUp(Entity entity)
        {
            _occupancyManager.PickUpOccupant(entity.occupant);
            _occupancyManager.ShowDroppableTiles();
            _dialogueSystem.HideDialogue(entity.transform);
            _activeDialogueTargets.Remove(entity.transform);
        }

        public void CancelPickUp(Entity entity)
        {
            if (entity == null)
                return;

            _occupancyManager.CancelPickUp(entity.occupant);
        }

        public void OnDrop()
        {
            _occupancyManager.HideDroppableTiles();
            _occupancyManager.HideAllTileMarkers();
            _pointer.Hide();
            UpdateViolationVisuals();
        }
        public void OnDrag(Draggable draggable, Droppable droppable)
        {
            if (!draggable.TryGetComponent(out Entity entity))
            {
                Debug.LogError($"Draggable {draggable.name} does not have an Entity component.");
                return;
            }

            _occupancyManager.HideAllTileMarkers();

            if (droppable == null || !droppable.TryGetComponent(out Occupiable destination))
            {
                _pointer.Hide();
                _hud.UpdateWants(null);
                return;
            }
            
            _pointer.MoveTo(destination.transform.position);

            var cell = destination.Grid.tilemap.WorldToCell(destination.transform.position);
            destination.Grid.ShowHintTilesFor(entity.occupant, (Vector2Int)cell);

            using (ListPool<Violation>.Get(out var violations))
            using (ListPool<Rule>.Get(out var violatedRules))
            {
                bool hasViolations = _occupancyManager.TryGetSimulatedViolations(entity.occupant, destination, violations);

                foreach (var violation in violations)
                    violatedRules.Add(violation.Rule);

                _hud.UpdateWants(violatedRules);
                if (!hasViolations)
                    return;

                destination.Grid.ShowViolatedTiles(violations);
            }
        }
        public void OnHover(Draggable draggable)
        {
            if (!draggable.TryGetComponent(out Entity entity))
            {
                Debug.LogError($"Draggable {draggable.name} does not have an Entity component.");
                return;
            }


            if (entity.occupant.Grid == null)
                return;

            _hud.UpdateCard(entity);
            
            using (ListPool<Violation>.Get(out var violations))
            using (ListPool<Rule>.Get(out var violatedRules))
            {
                bool hasViolations = entity.occupant.Grid.GetViolations(entity.occupant, violations);

                if (entity.occupant.Grid.gridType == GridType.Stage)
                {
                    foreach (var violation in violations)
                        violatedRules.Add(violation.Rule);

                    _hud.UpdateWants(violatedRules);
                }
                else
                {
                    _hud.UpdateWants(null);
                }

                if (!hasViolations)
                    return;

                entity.occupant.Grid.ShowViolatedTiles(violations);
            }
        }
        public void OnHoverExit(Draggable draggable)
        {
            _hud.HideCard();
            _occupancyManager.HideAllTileMarkers();
        }
        public bool TryDropEntity(Entity entity, Occupiable destination)
        {
            return TryDropEntity(entity, destination, out _, out _);
        }

        public bool TryDropEntity(
            Entity entity,
            Occupiable destination,
            out Occupant swappedOccupant,
            out Occupiable swappedDestination)
        {
            swappedOccupant = null;
            swappedDestination = null;

            if (entity == null)
                return false;

            if (!_occupancyManager.TryMoveOccupant(entity.occupant, destination, out swappedOccupant, out swappedDestination))
                return false;

            _interactedOccupants.Add(entity.occupant);
            if (swappedOccupant != null)
                _interactedOccupants.Add(swappedOccupant);

            return true;
        }

        void UpdateViolationVisuals()
        {
            _interactedOccupants.RemoveWhere(o => o == null);
            _activeDialogueTargets.RemoveWhere(t => t == null);

            if (_levelSystem.Judge())
            {
                _dialogueSystem.HideAllDialogues();
                _activeDialogueTargets.Clear();
                _hud.SetButtonAvailable();
                return;
            }

            var violations = _occupancyManager.GetViolations();
            using (HashSetPool<Transform>.Get(out var nextTargets))
            {
                foreach (var violation in violations)
                {
                    if (ShouldShowViolationDialogue(violation))
                        nextTargets.Add(violation.Occupant.transform);
                }

                foreach (var activeTarget in _activeDialogueTargets)
                {
                    if (!nextTargets.Contains(activeTarget))
                        _dialogueSystem.HideDialogue(activeTarget);
                }

                _activeDialogueTargets.Clear();
                foreach (var target in nextTargets)
                    _activeDialogueTargets.Add(target);
            }

            foreach (var violation in violations)
            {
                if (ShouldShowViolationDialogue(violation))
                    _dialogueSystem.ShowDialogue(violation.Occupant.transform, violation.Rule.ErrorDialogue);
            }

            if (violations.Count > 0) _hud.SetButtonUnavailable();
        }

        bool ShouldShowViolationDialogue(Violation violation)
        {
            return violation.Occupant != null
                && _interactedOccupants.Contains(violation.Occupant)
                && violation.Occupant.Grid != null
                && violation.Occupant.Grid.gridType == GridType.Stage;
        }
    }
}
