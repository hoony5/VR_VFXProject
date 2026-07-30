namespace Salmeun.Coroutine
{
    public sealed class CustomCoroutineToken
    {
        public bool Pause { get; set; }
        public bool Stop { get; set; }
        public bool KeepGoing { get; set; }
        public bool AwaitTask { get; set; }

        internal int BehaviourIndex { get; set; } = -1;

        public void Reset()
        {
            Pause = false;
            Stop = false;
            KeepGoing = false;
            AwaitTask = false;
        }
    }
}
