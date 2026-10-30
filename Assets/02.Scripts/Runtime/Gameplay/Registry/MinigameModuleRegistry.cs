using System;
using System.Collections.Generic;
using Multitask.Data;
using Multitask.Minigames;
using UnityEngine;

namespace Multitask.Gameplay
{
    public sealed class MinigameModuleRegistry
    {
        public delegate IMinigameModule Factory(int slotIndex, RectTransform playArea, MinigameDefinition definition);

        private readonly Dictionary<MinigameModuleKind, Factory> factories = new();

        public void Register(MinigameModuleKind kind, Factory factory)
        {
            if (kind == MinigameModuleKind.Unknown)
            {
                throw new ArgumentException("Unknown is not a registrable minigame kind.", nameof(kind));
            }
            factories[kind] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public IMinigameModule Create(int slotIndex, RectTransform playArea, MinigameDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }
            if (!factories.TryGetValue(definition.ModuleKind, out Factory factory))
            {
                throw new InvalidOperationException($"No module factory is registered for {definition.ModuleKind} ({definition.Id}).");
            }
            return factory(slotIndex, playArea, definition);
        }
    }
}
