using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Salmeun.Coroutine.Tests
{
    public sealed class CustomCoroutineTests
    {
        private sealed class StrictIterator : IEnumerator
        {
            private int _state;
            public object Current => _state == 1 ? null :
                throw new InvalidOperationException("Current outside valid iteration");
            public bool MoveNext() => ++_state == 1;
            public void Reset() => throw new NotSupportedException();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MovesBeforeCurrent_AndNullResumesNextTick(bool keepWaiting)
        {
            var scheduler = new CustomCoroutine { KeepWaiting = keepWaiting };
            var token = scheduler.StartCoroutine(new StrictIterator());
            scheduler.Update();
            Assert.IsTrue(token.IsRunning);
            scheduler.Update();
            Assert.IsFalse(token.IsRunning);
            Assert.IsNull(token.Failure);
        }

        [Test]
        public void NestedWaitResumesParentOnlyAfterChildFinishes()
        {
            var scheduler = new CustomCoroutine();
            var log = new List<int>();
            IEnumerator Child()
            {
                log.Add(2);
                yield return null;
                log.Add(3);
            }
            IEnumerator Parent()
            {
                log.Add(1);
                yield return Child();
                log.Add(4);
            }
            var token = scheduler.StartCoroutine(Parent());
            scheduler.Update();
            CollectionAssert.AreEqual(new[] { 1, 2 }, log);
            token.Pause = true;
            scheduler.Update();
            CollectionAssert.AreEqual(new[] { 1, 2 }, log);
            token.Pause = false;
            scheduler.Update();
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, log);
            Assert.IsFalse(token.IsRunning);
        }

        [Test]
        public void KeepGoingDisposesSuspendedNestedWork()
        {
            var scheduler = new CustomCoroutine();
            var disposed = false;
            var continued = false;
            IEnumerator Child()
            {
                try { yield return null; }
                finally { disposed = true; }
            }
            IEnumerator Parent()
            {
                yield return Child();
                continued = true;
            }
            var token = new CustomCoroutineToken { KeepGoing = true };
            scheduler.StartCoroutine(Parent(), token);
            scheduler.Update();
            Assert.IsTrue(disposed && continued);
            Assert.IsFalse(token.IsRunning);
        }

        [Test]
        public void CompletionCompactsAndOldTokenCannotStopAnotherEntry()
        {
            var scheduler = new CustomCoroutine();
            IEnumerator Pending() { while (true) yield return null; }
            IEnumerator Complete() { yield break; }
            var first = scheduler.StartCoroutine(Complete());
            var second = scheduler.StartCoroutine(Pending());
            scheduler.Update();
            Assert.IsFalse(first.IsRunning);
            Assert.IsTrue(second.IsRunning);
            scheduler.StopCoroutine(first);
            Assert.AreEqual(1, scheduler.Count);
            scheduler.StopCoroutine(second);
            Assert.AreEqual(0, scheduler.Count);
        }

        [Test]
        public void IndexedUpdateAlsoRemovesCompletedEntry()
        {
            var scheduler = new CustomCoroutine();
            IEnumerator Complete() { yield break; }
            var token = scheduler.StartCoroutine(Complete());
            scheduler.Update(0);
            Assert.AreEqual(0, scheduler.Count);
            Assert.IsFalse(token.IsRunning);
        }

        [Test]
        public void TokensAreExclusiveAndReplacementRetiresPreviousToken()
        {
            var first = new CustomCoroutine();
            var second = new CustomCoroutine();
            IEnumerator Pending() { while (true) yield return null; }
            var token = first.StartCoroutine(Pending());
            Assert.Throws<InvalidOperationException>(() => second.StartCoroutine(Pending(), token));
            second.StopCoroutine(token);
            Assert.AreEqual(1, first.Count);
            var replacement = new CustomCoroutineToken();
            first.SetToken(0, replacement);
            Assert.IsFalse(token.IsRunning);
            first.StopCoroutine(token);
            Assert.IsTrue(replacement.IsRunning);
            first.StopAllCoroutines();
            Assert.IsFalse(replacement.IsRunning);
        }

        [Test]
        public void SelfCancellationDisposesAndNewWorkWaitsForNextTick()
        {
            var scheduler = new CustomCoroutine();
            CustomCoroutineToken self = null;
            var childRan = false;
            var disposed = false;
            IEnumerator Child() { childRan = true; yield break; }
            IEnumerator Parent()
            {
                try
                {
                    scheduler.StopCoroutine(self);
                    scheduler.StartCoroutine(Child());
                    yield return null;
                    Assert.Fail("cancelled routine resumed");
                }
                finally { disposed = true; }
            }
            self = scheduler.StartCoroutine(Parent());
            scheduler.Update();
            Assert.IsTrue(disposed);
            Assert.IsFalse(self.IsRunning || childRan);
            scheduler.Update();
            Assert.IsTrue(childRan);
            Assert.AreEqual(0, scheduler.Count);
        }

        [Test]
        public void StopAllDuringUpdateDoesNotRunCancelledEntries()
        {
            var scheduler = new CustomCoroutine();
            var ran = false;
            IEnumerator First() { ran = true; yield break; }
            IEnumerator Last() { scheduler.StopAllCoroutines(); yield return null; }
            var first = scheduler.StartCoroutine(First());
            var last = scheduler.StartCoroutine(Last());
            scheduler.Update();
            Assert.IsFalse(ran || first.IsRunning || last.IsRunning);
            Assert.AreEqual(0, scheduler.Count);
        }

        [Test]
        public void AwaitTaskWaitsAndPauseDoesNotConsumePendingTask()
        {
            var scheduler = new CustomCoroutine();
            var task = new TaskCompletionSource<bool>();
            var completed = false;
            IEnumerator Work() { yield return task.Task; completed = true; }
            var token = new CustomCoroutineToken { AwaitTask = true };
            scheduler.StartCoroutine(Work(), token);
            scheduler.Update();
            Assert.IsFalse(completed);
            token.Pause = true;
            task.SetResult(true);
            scheduler.Update();
            Assert.IsFalse(completed);
            token.Pause = false;
            scheduler.Update();
            Assert.IsTrue(completed);
            Assert.IsFalse(token.IsRunning);
        }

        [Test]
        public void ImmediateLoopHasBoundedWork()
        {
            var scheduler = new CustomCoroutine();
            var ticks = 0;
            IEnumerator Work() { while (true) { ticks++; yield return 1; } }
            var token = scheduler.StartCoroutine(Work());
            scheduler.Update();
            Assert.That(ticks, Is.InRange(1, 256));
            Assert.IsTrue(token.IsRunning);
            scheduler.StopCoroutine(token);
            Assert.AreEqual(0, scheduler.Count);
        }

        [Test]
        public void WaitEventReuseDoesNotRetainPreviousExtraTick()
        {
            var wait = new WaitEvent(() => false);
            Assert.IsTrue(wait.keepWaiting);
            wait.WaitUntil(() => true);
            Assert.IsFalse(wait.keepWaiting);
            wait.WaitWhile(() => true);
            Assert.IsTrue(wait.keepWaiting);
            wait.WaitWhile(() => false);
            Assert.IsFalse(wait.keepWaiting);
        }

        [Test]
        public void WaitSecondsRejectsNonFiniteDuration()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaitSeconds(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaitSeconds(float.PositiveInfinity));
            var wait = new WaitSeconds(3600f);
            Assert.IsTrue(wait.keepWaiting);
        }
    }
}
