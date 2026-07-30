using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;

namespace Salmeun.Coroutine
{
    public sealed class CustomCoroutine
    {
        private const int DefaultCapacity = 16;

        private readonly List<CustomCoroutineInternal> _behaviours;

        // 완료된 코루틴 인스턴스 재활용 — GC 할당 제거
        private static readonly Stack<CustomCoroutineInternal> Pool = new(DefaultCapacity);

        // true면 yield return null마다 1프레임 대기 (Unity 기본 동작)
        public bool KeepWaiting { get; set; }

        public int Count => _behaviours.Count;

        public CustomCoroutine()
        {
            _behaviours = new List<CustomCoroutineInternal>(DefaultCapacity);
        }

        public CustomCoroutineToken StartCoroutine(IEnumerator routine)
        {
            var token = new CustomCoroutineToken();
            StartCoroutine(routine, token);
            return token;
        }

        public void StartCoroutine(IEnumerator routine, CustomCoroutineToken token)
        {
            var item = Pool.Count > 0 ? Pool.Pop() : new CustomCoroutineInternal();
            item.Init(routine, token);

            token.BehaviourIndex = _behaviours.Count;
            _behaviours.Add(item);
        }

        public void SetToken(int index, CustomCoroutineToken token)
        {
            if (index < 0 || index >= _behaviours.Count) return;
            _behaviours[index].SetToken(token);
            token.BehaviourIndex = index;
        }

        public void StopCoroutine(CustomCoroutineToken token)
        {
            if (_behaviours.Count == 0) return;
            if (token.BehaviourIndex < 0 || token.BehaviourIndex >= _behaviours.Count) return;

            var item = _behaviours[token.BehaviourIndex];
            _behaviours.RemoveAt(token.BehaviourIndex);
            ReindexFrom(token.BehaviourIndex);
            token.BehaviourIndex = -1;
            ReturnToPool(item);
        }

        public void StopAllCoroutines()
        {
            for (var i = 0; i < _behaviours.Count; i++)
            {
                _behaviours[i].Token.BehaviourIndex = -1;
                ReturnToPool(_behaviours[i]);
            }

            _behaviours.Clear();
        }

        public void Update()
        {
            for (var i = _behaviours.Count - 1; i >= 0; i--)
            {
                if (!Process(_behaviours[i])) continue;

                var item = _behaviours[i];
                item.Token.BehaviourIndex = -1;
                _behaviours.RemoveAt(i);
                ReturnToPool(item);
            }
        }

        public void Update(int index)
        {
            if (index < 0 || index >= _behaviours.Count) return;
            Process(_behaviours[index]);
        }

        [Conditional("UNITY_EDITOR")]
        public void DebugBehavioursToken()
        {
            foreach (var behaviour in _behaviours)
            {
                var t = behaviour.Token;
                Debug.Log(
                    $"==========\n" +
                    $"BehaviourIndex ? {t.BehaviourIndex}\n" +
                    $" | Pause ? {t.Pause}\n" +
                    $" | Stop ? {t.Stop}\n" +
                    $" | AwaitTask ? {t.AwaitTask}\n" +
                    $" | KeepGoing ? {t.KeepGoing}\n" +
                    $"==========");
            }
        }

        private static void ReturnToPool(CustomCoroutineInternal item)
        {
            item.Clear();
            Pool.Push(item);
        }

        private void ReindexFrom(int startIndex)
        {
            for (var i = startIndex; i < _behaviours.Count; i++)
                _behaviours[i].Token.BehaviourIndex = i;
        }

        // true = 코루틴 완료 (제거 대상), false = 대기 중
        private bool Process(CustomCoroutineInternal behaviour)
        {
            return ProcessRoutine(behaviour.Routine, behaviour.Token, behaviour);
        }

        private bool ProcessRoutine(IEnumerator routine, CustomCoroutineToken token, CustomCoroutineInternal owner)
        {
            if (routine == null) return true;

            do
            {
                if (token.Stop) break;
                if (token.Pause) return false;

                object current = routine.Current;

                switch (current)
                {
                    // WaitWhile, WaitUntil, WaitSeconds, WaitEvent 등 모든 CustomYieldInstruction
                    case CustomYieldInstruction { keepWaiting: true }:
                        return false;

                    case CustomYieldInstruction { keepWaiting: false }:
                        continue;

                    case WaitForEndOfFrame:
                    case WaitForFixedUpdate:
                    case null:
                        if (KeepWaiting) return false;
                        owner.IsReturnNull = !owner.IsReturnNull;
                        if (owner.IsReturnNull) return false;
                        continue;
                }

                if (current is Task task)
                {
                    if (!token.AwaitTask || task.IsCompleted || task.IsCanceled || task.IsFaulted)
                        continue;

                    return false;
                }

                if (current is not IEnumerator nested) continue;

                bool nestedDone = ProcessRoutine(nested, token, owner);

                // KeepGoing: 중첩 완료 여부와 무관하게 외부 루프 계속
                // !KeepGoing: 중첩 실행 중에는 외부 대기
                if (token.KeepGoing ? !nestedDone : nestedDone)
                    continue;

                return true;

            } while (routine.MoveNext());

            return true;
        }
    }
}
