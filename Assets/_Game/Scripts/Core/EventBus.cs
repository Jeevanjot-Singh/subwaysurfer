using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Marker for anything published through the <see cref="EventBus"/>.</summary>
    public interface IEvent { }

    /// <summary>
    /// Typed, allocation-light publish/subscribe hub. Decouples systems: a publisher never knows
    /// who (if anyone) listens. Handlers are stored per concrete event type.
    ///
    /// Thread-affinity: call only from the Unity main thread.
    /// Re-entrancy: publishing iterates a snapshot, so a handler may safely subscribe/unsubscribe.
    /// </summary>
    public static class EventBus
    {
        // One invocation list per event type. Stored as Delegate to keep the dictionary non-generic.
        private static readonly Dictionary<Type, Delegate> _handlers = new();

        public static void Subscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            var key = typeof(T);
            _handlers[key] = _handlers.TryGetValue(key, out var existing)
                ? Delegate.Combine(existing, handler)
                : handler;
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : IEvent
        {
            if (handler == null) return;
            var key = typeof(T);
            if (!_handlers.TryGetValue(key, out var existing)) return;

            var updated = Delegate.Remove(existing, handler);
            if (updated == null) _handlers.Remove(key);
            else _handlers[key] = updated;
        }

        public static void Publish<T>(T evt) where T : IEvent
        {
            if (!_handlers.TryGetValue(typeof(T), out var d) || d is not Action<T> action) return;

            // Snapshot via GetInvocationList so handlers can mutate subscriptions mid-dispatch,
            // and so one throwing handler doesn't starve the rest.
            foreach (var del in action.GetInvocationList())
            {
                try { ((Action<T>)del).Invoke(evt); }
                catch (Exception e) { UnityEngine.Debug.LogException(e); }
            }
        }

        /// <summary>Wipe all subscriptions. Call on full teardown / play-mode exit in the editor.</summary>
        public static void Clear() => _handlers.Clear();
    }
}
