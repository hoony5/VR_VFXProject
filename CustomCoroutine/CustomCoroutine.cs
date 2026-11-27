using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Salmeun.Coroutine
{
    // Main-thread scheduler. A tick is one call to Update, not necessarily
    // one rendered frame (the host chooses its update phase).
    public sealed class CustomCoroutine
    {
        private const int DefaultCapacity = 16;
        private const int MaximumPoolSize = 64;
        private const int MaximumStepsPerTick = 256;
        private const int MaximumNestedDepth = 64;
        private readonly List<CustomCoroutineInternal> _behaviours = new(DefaultCapacity);
        private readonly List<CustomCoroutineInternal> _retired = new(DefaultCapacity);
        private readonly Stack<CustomCoroutineInternal> _pool = new(DefaultCapacity);
        private bool _updating;

        // Null and explicit phase waits always suspend for a scheduler tick.
        // With KeepWaiting, opaque yielded values also suspend for one tick.
        public bool KeepWaiting { get; set; }
        public int Count => _behaviours.Count;

        public CustomCoroutineToken StartCoroutine(IEnumerator routine)
        {
            var token = new CustomCoroutineToken();
            StartCoroutine(routine, token);
            return token;
        }

        public void StartCoroutine(IEnumerator routine, CustomCoroutineToken token)
        {
            if (routine == null) throw new ArgumentNullException(nameof(routine));
            if (token == null) throw new ArgumentNullException(nameof(token));
            if (token.Entry != null) throw new InvalidOperationException("Token already belongs to an active coroutine");
            var item = _pool.Count > 0 ? _pool.Pop() : new CustomCoroutineInternal();
            item.Init(this, routine, token, _behaviours.Count);
            _behaviours.Add(item);
        }

        public void SetToken(int index, CustomCoroutineToken token)
        {
            if (index < 0 || index >= _behaviours.Count) return;
            if (token == null) throw new ArgumentNullException(nameof(token));
            var item = _behaviours[index];
            if (item.Cancelled || item.Token == token) return;
            if (token.Entry != null) throw new InvalidOperationException("Token already belongs to an active coroutine");
            item.SetToken(token, index);
        }

        public void StopCoroutine(CustomCoroutineToken token)
        {
            var item = token?.Entry;
            if (item == null || item.Owner != this || item.Token != token) return;
            item.Cancelled = true;
            SweepWhenIdle();
        }

        public void StopAllCoroutines()
        {
            foreach (var item in _behaviours) item.Cancelled = true;
            SweepWhenIdle();
        }

        public void Update() => Tick(-1);

        public void Update(int index)
        {
            if (index >= 0 && index < _behaviours.Count) Tick(index);
        }

        private void Tick(int index)
        {
            if (_updating) return;
            _updating = true;
            try
            {
                // New entries appended by a routine are first processed on
                // the next tick. Stop requests never remove an executing item.
                if (index >= 0) Process(_behaviours[index]);
                else
                    for (var i = _behaviours.Count - 1; i >= 0; i--)
                        Process(_behaviours[i]);
            }
            finally
            {
                try { Sweep(); }
                finally { _updating = false; }
            }
        }

        private void SweepWhenIdle()
        {
            if (_updating) return;
            _updating = true;
            try { Sweep(); }
            finally { _updating = false; }
        }

        private void Sweep()
        {
            // Compact once, then release enumerators. Cleanup callbacks may
            // safely request more work without invalidating token ownership.
            var write = 0;
            for (var read = 0; read < _behaviours.Count; read++)
            {
                var item = _behaviours[read];
                if (item.Cancelled || item.Token.Stop)
                {
                    item.DetachToken();
                    _retired.Add(item);
                    continue;
                }
                _behaviours[write] = item;
                item.Token.BehaviourIndex = write++;
            }
            if (write < _behaviours.Count)
                _behaviours.RemoveRange(write, _behaviours.Count - write);
            foreach (var item in _retired)
            {
                item.Clear();
                if (_pool.Count < MaximumPoolSize) _pool.Push(item);
            }
            _retired.Clear();
        }

        private void Process(CustomCoroutineInternal item)
        {
            try
            {
                for (var step = 0; step < MaximumStepsPerTick; step++)
                {
                    if (item.Cancelled || item.Token.Stop) return;
                    if (item.Token.Pause) return;
                    if (item.Depth == 0) { item.Cancelled = true; return; }
                    var frame = item.Top;
                    if (frame.Pending != null)
                    {
                        var waiting = IsWaiting(frame.Pending, item.Token);
                        if (item.Cancelled || item.Token.Stop) return;
                        if (!waiting) item.SetPending(null);
                        if (item.Token.Pause) return;
                        if (waiting)
                        {
                            if (ContinueParent(item)) continue;
                            return;
                        }
                    }

                    // IEnumerator.Current is undefined before MoveNext.
                    if (!frame.Routine.MoveNext())
                    {
                        item.Pop();
                        continue;
                    }
                    if (item.Cancelled || item.Token.Stop) return;
                    var yielded = frame.Routine.Current;
                    switch (yielded)
                    {
                        case null:
                        case WaitForEndOfFrame:
                        case WaitForFixedUpdate:
                            if (ContinueParent(item)) continue;
                            return;
                        case CustomYieldInstruction:
                        case Task:
                        case AsyncOperation:
                            var pending = IsWaiting(yielded, item.Token);
                            if (item.Cancelled || item.Token.Stop) return;
                            if (!pending) continue;
                            item.SetPending(yielded);
                            if (item.Token.Pause) return;
                            if (ContinueParent(item)) continue;
                            return;
                        case IEnumerator nested:
                            if (item.Depth >= MaximumNestedDepth || item.Contains(nested))
                                throw new InvalidOperationException("Cyclic or excessively deep nested coroutine");
                            item.Push(nested);
                            continue;
                        case YieldInstruction:
                            throw new NotSupportedException("Use WaitSeconds/CustomYieldInstruction for custom scheduler waits");
                        default:
                            if (!KeepWaiting || ContinueParent(item)) continue;
                            return;
                    }
                }
                // An iterator that never yields a wait cannot monopolize
                // the thread. Its current stack resumes on the next tick.
            }
            catch (Exception error)
            {
                item.Token.Failure = error;
                item.Cancelled = true;
                Debug.LogException(error);
            }
        }

        private static bool IsWaiting(object yielded, CustomCoroutineToken token)
        {
            switch (yielded)
            {
                case CustomYieldInstruction custom:
                    return custom.keepWaiting;
                case AsyncOperation operation:
                    return !operation.isDone;
                case Task task when token.AwaitTask:
                    if (!task.IsCompleted) return true;
                    task.GetAwaiter().GetResult();
                    return false;
                default:
                    return false;
            }
        }

        // Legacy nonblocking mode: when a nested iterator suspends,
        // abandon its remaining work (dispose it) and continue its parent.
        // It is NOT a separately scheduled/background coroutine.
        private static bool ContinueParent(CustomCoroutineInternal item)
        {
            if (!item.Token.KeepGoing || item.Depth <= 1) return false;
            while (item.Depth > 1) item.Pop();
            return true;
        }

        [Conditional("UNITY_EDITOR")]
        public void DebugBehavioursToken()
        {
            foreach (var behaviour in _behaviours)
            {
                var token = behaviour.Token;
                Debug.Log($"Index: {token.BehaviourIndex} | Pause: {token.Pause} | Stop: {token.Stop} | AwaitTask: {token.AwaitTask} | KeepGoing: {token.KeepGoing}");
            }
        }
    }
}
