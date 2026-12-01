// Adapted from Lustline Refactor/Assets/Runtime/Core/MessageBus.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace Prison.Core
{
    public sealed class MessageBus
    {
        private readonly Dictionary<Type, List<Subscription>> _subscriptions = new();
        private long _nextOrder;

        public IDisposable Subscribe<TMessage>(Action<TMessage> handler, int priority = 0)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            Type messageType = typeof(TMessage);
            if (!_subscriptions.TryGetValue(messageType, out var list))
            {
                list = new List<Subscription>();
                _subscriptions.Add(messageType, list);
            }

            var subscription = new Subscription(
                messageType,
                message => handler((TMessage)message),
                priority,
                _nextOrder++,
                Unsubscribe);

            list.Add(subscription);
            list.Sort((left, right) =>
            {
                int priorityComparison = right.Priority.CompareTo(left.Priority);
                return priorityComparison != 0
                    ? priorityComparison
                    : left.Order.CompareTo(right.Order);
            });

            return subscription;
        }

        public void Publish<TMessage>(TMessage message)
        {
            Type messageType = typeof(TMessage);
            if (!_subscriptions.TryGetValue(messageType, out var list)) return;

            foreach (var subscription in list.ToArray())
                subscription.Invoke(message);
        }

        public void Clear()
        {
            foreach (var list in _subscriptions.Values.ToArray()) foreach (var subscription in list.ToArray()) subscription.Dispose();
            _subscriptions.Clear();
        }

        private void Unsubscribe(Subscription subscription)
        {
            if (!_subscriptions.TryGetValue(subscription.MessageType, out var list)) return;

            list.Remove(subscription);
            if (list.Count == 0) _subscriptions.Remove(subscription.MessageType);
        }

        private sealed class Subscription : IDisposable
        {
            private readonly Action<object> _handler;
            private readonly Action<Subscription> _unsubscribe;
            private bool _isDisposed;

            public Subscription(
                Type messageType,
                Action<object> handler,
                int priority,
                long order,
                Action<Subscription> unsubscribe)
            {
                MessageType = messageType;
                _handler = handler;
                Priority = priority;
                Order = order;
                _unsubscribe = unsubscribe;
            }

            public Type MessageType { get; }
            public int Priority { get; }
            public long Order { get; }

            public void Invoke(object message)
            {
                if (!_isDisposed) _handler(message);
            }

            public void Dispose()
            {
                if (_isDisposed) return;

                _isDisposed = true;
                _unsubscribe(this);
            }
        }
    }
}
