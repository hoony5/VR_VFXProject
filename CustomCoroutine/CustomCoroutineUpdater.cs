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
        private readonly List<CustomCoroutine> _snapshot = new(DefaultCapacity);
        private bool _ticking;

        [SerializeField] private UpdateTiming updateTiming;
        [SerializeField] private bool debugOn;

        private void OnDisable()
        {
            ClearCoroutines();
        }

        public int IndexOf(CustomCoroutine coroutine) => _coroutines.IndexOf(coroutine);

        public void Add(CustomCoroutine coroutine)
        {
            if (coroutine == null || _coroutines.Contains(coroutine)) return;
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
            if (_ticking) return;
            _ticking = true;
            try
            {
                _snapshot.AddRange(_coroutines);
                foreach (var c in _snapshot)
                {
                    if (!isActiveAndEnabled || !_coroutines.Contains(c)) continue;
                    c.Update();
                    if (debugOn) c.DebugBehavioursToken();
                }
            }
            finally
            {
                _snapshot.Clear();
                _ticking = false;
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
