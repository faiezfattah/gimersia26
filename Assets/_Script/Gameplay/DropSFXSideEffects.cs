using System;
using Gimersia.Feature.DragAndDrop;
using Gimersia.Feature.Occupancy;
using Oneiric.Core.EventBus;
using UnityEngine;

public class DropSFXSideEffects : MonoBehaviour {
    IDisposable[] _subs;
    void Awake()
    {
        _subs = new IDisposable[]
        {
            EventBus.Bind<DropEvent>(evt => {
                if (!evt.Droppable.TryGetComponent(out Occupiable occupiable)) return;
                if (occupiable.Traits.HasFlag(TileTraitFlags.Water)) {
                    // call sfx
                }
                if (occupiable.Traits.HasFlag(TileTraitFlags.Land)) {
                    // call sfx
                }
                if (occupiable.Traits.HasFlag(TileTraitFlags.Sitting)) {
                    // call sfx
                }
            }),
        };
    }
    void OnDestroy()
    {
        foreach (var sub in _subs)
        {
            sub.Dispose();
        }
    }
}