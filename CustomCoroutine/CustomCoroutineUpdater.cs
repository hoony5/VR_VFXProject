using System.Collections.Generic;
using UnityEngine;

namespace Salmeun.Coroutine
{
    public enum UpdateTiming
    {
        UnityEventCallBack,
        FixedUpdate,
        Update,
        LateUpdate
    }

    public sealed class CustomCoroutineUpdater : MonoBehaviour
    {
        private const int DefaultCapacity = 32;

        private readonly List<CustomCoroutine> _coroutines = new(DefaultCapacity);

        [SerializeField] private UpdateTiming updateTiming;
        [SerializeField] private bool debugOn;

        private void OnDisable()
        {
            ClearCoroutines();
        }

        public int IndexOf(CustomCoroutine coroutine) => _coroutines.IndexOf(coroutine);

        public void Add(CustomCoroutine coroutine)
        {
            if (_coroutines.Contains(coroutine)) return;
            _coroutines.Add(coroutine);
        }

        public void Remove(CustomCoroutine coroutine)
        {
            _coroutines.Remove(coroutine);
        }

        public void ClearCoroutines()
        {
            _coroutines.Clear();
        }

        private void TickCoroutines()
        {
            foreach (var c in _coroutines)
            {
                c.Update();

                if (debugOn)
                    c.DebugBehavioursToken();
            }
        }

        private void FixedUpdate()
        {
            if (updateTiming is not (UpdateTiming.FixedUpdate or UpdateTiming.UnityEventCallBack)) return;
            if (_coroutines.Count == 0) return;
            TickCoroutines();
        }

        private void Update()
        {
            if (updateTiming is not (UpdateTiming.Update or UpdateTiming.UnityEventCallBack)) return;
            if (_coroutines.Count == 0) return;
            TickCoroutines();
        }

        private void LateUpdate()
        {
            if (updateTiming is not (UpdateTiming.LateUpdate or UpdateTiming.UnityEventCallBack)) return;
            if (_coroutines.Count == 0) return;
            TickCoroutines();
        }
    }
}
