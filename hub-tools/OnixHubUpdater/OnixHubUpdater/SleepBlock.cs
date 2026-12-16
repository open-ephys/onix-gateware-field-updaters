using System.Runtime.InteropServices;

namespace OnixHubUpdater
{
    /// <summary>
    /// Keeps Windows from going to sleep when idle, until disposed. It does
    /// not stop the user from putting the machine to sleep.
    /// </summary>
    /// <remarks>
    /// The request belongs to the calling thread, so create and dispose it on
    /// the same thread, such as the UI thread.
    /// </remarks>
    internal sealed partial class SleepBlock : IDisposable
    {
        const uint ES_CONTINUOUS = 0x80000000;
        const uint ES_SYSTEM_REQUIRED = 0x00000001;

        [LibraryImport("kernel32.dll")]
        private static partial uint SetThreadExecutionState(uint esFlags);

        public SleepBlock() => SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED);

        public void Dispose() => SetThreadExecutionState(ES_CONTINUOUS);
    }
}
