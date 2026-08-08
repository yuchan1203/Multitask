using System;
using System.Collections.Generic;

namespace Multitask.Events
{
    public sealed class GameEventBus
    {
        private readonly Dictionary<GameEventType, Action<GameEventMessage>> handlers = new();

        public IDisposable Subscribe(GameEventType eventType, Action<GameEventMessage> handler)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            handlers.TryGetValue(eventType, out Action<GameEventMessage> existing);
            handlers[eventType] = existing + handler;
            return new Subscription(this, eventType, handler);
        }

        public void Publish(GameEventMessage message)
        {
            if (handlers.TryGetValue(message.Type, out Action<GameEventMessage> handler))
            {
                handler?.Invoke(message);
            }
        }

        public void Clear()
        {
            handlers.Clear();
        }

        private void Unsubscribe(GameEventType eventType, Action<GameEventMessage> handler)
        {
            if (!handlers.TryGetValue(eventType, out Action<GameEventMessage> existing))
            {
                return;
            }

            existing -= handler;
            if (existing == null)
            {
                handlers.Remove(eventType);
            }
            else
            {
                handlers[eventType] = existing;
            }
        }

        private sealed class Subscription : IDisposable
        {
            private GameEventBus owner;
            private readonly GameEventType eventType;
            private readonly Action<GameEventMessage> handler;

            public Subscription(GameEventBus owner, GameEventType eventType, Action<GameEventMessage> handler)
            {
                this.owner = owner;
                this.eventType = eventType;
                this.handler = handler;
            }

            public void Dispose()
            {
                GameEventBus currentOwner = owner;
                owner = null;
                currentOwner?.Unsubscribe(eventType, handler);
            }
        }
    }
}
