using System;
using System.Collections.Generic;
using Colossal.UI.Binding;
using Game.Tools;
using Game.UI;
using TrafficManager.Systems.Pathfind;
using Unity.Collections;

namespace TrafficManager.Systems.UI
{
    public partial class BaseModUISystem : UISystemBase
    {
        private const int DEFAULT_INTERVAL = 256;
        private readonly Dictionary<IUpdateBinding, (Func<bool> shouldUpdate, bool forceUpdate, int interval)> m_ConditionalUpdateBindings = new();
        private bool m_Modified;

        protected void AddConditionalUpdateGetterValueBinding<T>(
            string name,
            Func<T> getter,
            Func<bool> shouldUpdate,
            IWriter<T> writer = null,
            EqualityComparer<T> comparer = null,
            int interval = DEFAULT_INTERVAL
        )
        {
            Action forceUpdateEvent = null;
            AddConditionalUpdateGetterValueBinding(name, getter, shouldUpdate, ref forceUpdateEvent, writer, comparer, interval);
        }

        protected void AddConditionalUpdateGetterValueBinding<T>(
            string name,
            Func<T> getter,
            Func<bool> shouldUpdate,
            ref Action forceUpdateEvent,
            IWriter<T> writer = null,
            EqualityComparer<T> comparer = null,
            int interval = DEFAULT_INTERVAL
        )
        {
            var binding = new GetterValueBinding<T>(nameof(TrafficManager), name, getter, writer, comparer);
            AddBinding(binding);
            m_ConditionalUpdateBindings.Add(binding, (shouldUpdate, false, interval));
            forceUpdateEvent += () =>
            {
                m_ConditionalUpdateBindings[binding] = (shouldUpdate, true, interval);
            };
        }

        protected void AddConditionalUpdateGetterMapBinding<K, V>(
            string name,
            Func<K, V> getter,
            Func<bool> shouldUpdate,
            IReader<K> keyReader = null,
            IWriter<K> keyWriter = null,
            IWriter<V> valueWriter = null,
            EqualityComparer<V> comparer = null
        )
        {
            Action forceUpdateEvent = null;
            AddConditionalUpdateGetterMapBinding(name, getter, shouldUpdate, ref forceUpdateEvent, keyReader, keyWriter, valueWriter, comparer);
        }

        protected void AddConditionalUpdateGetterMapBinding<K, V>(
            string name,
            Func<K, V> getter,
            Func<bool> shouldUpdate,
            ref Action forceUpdateEvent,
            IReader<K> keyReader = null,
            IWriter<K> keyWriter = null,
            IWriter<V> valueWriter = null,
            EqualityComparer<V> comparer = null,
            int interval = DEFAULT_INTERVAL
        )
        {
            var binding = new GetterMapBinding<K, V>(nameof(TrafficManager), name, getter, keyReader, keyWriter, valueWriter, comparer);
            AddBinding(binding);
            m_ConditionalUpdateBindings.Add(binding, (shouldUpdate, false, interval));
            forceUpdateEvent += () =>
            {
                m_ConditionalUpdateBindings[binding] = (shouldUpdate, true, interval);
            };
        }

        protected void AddTriggerBinding(string name, Action callback)
        {
            AddBinding(new TriggerBinding(nameof(TrafficManager), name, () =>
                {
                    callback?.Invoke();
                    m_Modified = true;
                }));
        }

        protected void AddTriggerBinding<T>(string name, Action<T> callback, IReader<T> reader = null)
        {
            AddBinding(
                new TriggerBinding<T>(
                    nameof(TrafficManager),
                    name,
                    (value) =>
                    {
                        callback?.Invoke(value);
                        m_Modified = true;
                    },
                    reader
                )
            );
        }

        protected void AddTriggerBinding<T1, T2>(string name, Action<T1, T2> callback, IReader<T1> reader1 = null, IReader<T2> reader2 = null)
        {
            AddBinding(
                new TriggerBinding<T1, T2>(
                    nameof(TrafficManager),
                    name,
                    (value1, value2) =>
                    {
                        callback?.Invoke(value1, value2);
                        m_Modified = true;
                    },
                    reader1,
                    reader2
                )
            );
        }

        protected void AddCallBinding<T1, TResult>(string name, Func<T1, TResult> callback, IReader<T1> reader1 = null)
        {
            AddBinding(
                new CallBinding<T1, TResult>(
                    nameof(TrafficManager),
                    name,
                    (value1) =>
                    {
                        var rs = callback(value1);
                        m_Modified = true;
                        return rs;
                    },
                    reader1
                )
            );
        }

        private List<IUpdateBinding> m_NeedClearForceUpdateList = new List<IUpdateBinding>();

        protected override void OnUpdate()
        {
            base.OnUpdate();

            m_NeedClearForceUpdateList.Clear();
            foreach (var (binding, (shouldUpdate, forceUpdate, interval)) in m_ConditionalUpdateBindings)
            {
                if (m_Modified || forceUpdate || (UnityEngine.Time.frameCount % interval == 0 && shouldUpdate()))
                {
                    binding.Update();
                }
                if (forceUpdate)
                {
                    m_NeedClearForceUpdateList.Add(binding);
                }
            }
            foreach (var binding in m_NeedClearForceUpdateList)
            {
                var (shouldUpdate, forceUpdate, interval) = m_ConditionalUpdateBindings[binding];
                m_ConditionalUpdateBindings[binding] = (shouldUpdate, false, interval);
            }
            m_Modified = false;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
        }
    }
}
