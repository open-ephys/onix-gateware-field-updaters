namespace OnixHubUpdater
{
    /// <summary>
    /// The waits and timeouts that hub logic uses. The default waits for real;
    /// tests override it so that power-up sequences run without delay.
    /// </summary>
    internal class HubTiming
    {
        public static readonly HubTiming Default = new();

        /// <summary>
        /// Blocks the calling thread, for steps whose timing matters to the
        /// hardware, such as the HS64 charge pulse.
        /// </summary>
        public virtual void Sleep(int milliseconds) => Thread.Sleep(milliseconds);

        public virtual Task Delay(int milliseconds) => Task.Delay(milliseconds);

        /// <summary>
        /// How long to wait for the hub programmer to change state before
        /// giving up.
        /// </summary>
        public virtual int ProgrammerTimeoutMs => 5000;

        /// <summary>
        /// How long the link test runs before a write to a hub with a backup
        /// image.
        /// </summary>
        public virtual int LinkTestMs => 5000;

        /// <summary>
        /// How long the link test runs before a write to a hub without a
        /// backup image, which may need to be returned for repair if the write
        /// fails.
        /// </summary>
        public virtual int StrictLinkTestMs => 10000;
    }
}
