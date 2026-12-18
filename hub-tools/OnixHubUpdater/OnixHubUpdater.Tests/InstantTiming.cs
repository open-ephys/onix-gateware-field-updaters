namespace OnixHubUpdater.Tests
{
    /// <summary>
    /// Timing that does not wait, so power-up sequences run instantly. Waits
    /// are recorded in the hub's event log, interleaved with voltage writes.
    /// </summary>
    internal sealed class InstantTiming(FakeHub? hub = null, int programmerTimeoutMs = 200, int linkTestMs = 20, int strictLinkTestMs = 40) : HubTiming
    {
        public override void Sleep(int milliseconds) => hub?.RecordWait("sleep", milliseconds);

        public override Task Delay(int milliseconds)
        {
            hub?.RecordWait("delay", milliseconds);
            return Task.CompletedTask;
        }

        public override int ProgrammerTimeoutMs => programmerTimeoutMs;

        // NB: The link test runs for real time, so keep it short
        public override int LinkTestMs => linkTestMs;

        public override int StrictLinkTestMs => strictLinkTestMs;
    }
}
