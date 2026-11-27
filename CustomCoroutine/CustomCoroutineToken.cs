using System;

namespace Salmeun.Coroutine
{
    public sealed class CustomCoroutineToken
    {
        public bool Pause { get; set; }
        public bool Stop { get; set; }
        public bool KeepGoing { get; set; }
        public bool AwaitTask { get; set; }

        internal int BehaviourIndex { get; set; } = -1;
        internal CustomCoroutineInternal Entry { get; set; }
        public bool IsRunning => Entry != null;
        public Exception Failure { get; internal set; }

        public void Reset()
        {
            Pause = false;
            Stop = false;
            KeepGoing = false;
            AwaitTask = false;
            Failure = null;
        }
    }
}
