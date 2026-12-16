namespace CSHubUpdater.Tests
{
    /// <summary>
    /// Timing that does not wait, so power-up sequences run instantly. Waits
    /// are recorded in the hub's event log, interleaved with voltage writes.
    /// </summary>
    internal sealed class InstantTiming(FakeHub? hub = null, int programmerTimeoutMs = 200) : HubTiming
    {
        public override void Sleep(int milliseconds) => hub?.RecordWait("sleep", milliseconds);

        public override Task Delay(int milliseconds)
        {
            hub?.RecordWait("delay", milliseconds);
            return Task.CompletedTask;
        }

        public override int ProgrammerTimeoutMs => programmerTimeoutMs;
    }
}
