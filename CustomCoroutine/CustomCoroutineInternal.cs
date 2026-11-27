using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Salmeun.Coroutine
{
    internal sealed class CustomCoroutineInternal
    {
        internal struct Frame
        {
            internal IEnumerator Routine;
            internal object Pending;
        }

        private readonly List<Frame> _frames = new(4);
        internal CustomCoroutine Owner { get; private set; }
        internal CustomCoroutineToken Token { get; private set; }
        internal bool Cancelled { get; set; }
        internal int Depth => _frames.Count;
        internal Frame Top => _frames[_frames.Count - 1];

        internal void Init(CustomCoroutine owner, IEnumerator routine, CustomCoroutineToken token, int index)
        {
            Owner = owner;
            Cancelled = false;
            SetToken(token, index);
            Push(routine);
        }

        internal void SetToken(CustomCoroutineToken token, int index)
        {
            if (Token != null) DetachToken();
            Token = token;
            token.Entry = this;
            token.BehaviourIndex = index;
            token.Failure = null;
        }

        internal void DetachToken()
        {
            Token.Entry = null;
            Token.BehaviourIndex = -1;
        }

        internal void Push(IEnumerator routine) => _frames.Add(new Frame { Routine = routine });

        internal bool Contains(IEnumerator routine)
        {
            foreach (var frame in _frames)
                if (ReferenceEquals(frame.Routine, routine)) return true;
            return false;
        }

        internal void SetPending(object pending)
        {
            var index = _frames.Count - 1;
            var frame = _frames[index];
            frame.Pending = pending;
            _frames[index] = frame;
        }

        internal void Pop()
        {
            var routine = Top.Routine;
            _frames.RemoveAt(_frames.Count - 1);
            if (routine is IDisposable disposable)
            {
                try { disposable.Dispose(); }
                catch (Exception error) { Debug.LogException(error); }
            }
        }

        internal void Clear()
        {
            while (Depth > 0) Pop();
            Token = null;
            Owner = null;
            Cancelled = false;
        }
    }
}
