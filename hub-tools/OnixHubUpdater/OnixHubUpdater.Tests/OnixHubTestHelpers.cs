namespace OnixHubUpdater.Tests
{
    internal static class OnixHubTestHelpers
    {
        public static Task<OnixHub> Connect(FakeHub fake, int portIndex = 0, uint? hubId = null)
            => OnixHub.CreateFromHubInfoAsync(() => fake, portIndex, hubId ?? fake.HubId, new InstantTiming(fake));

        public static double RegisterToVolts(uint register) => register / 10.0;
    }

    internal sealed record TestBitFile(ReadOnlyMemory<byte> Data, ushort HubId = 4, ushort HwRevision = 0x0200, ushort FwVer = 5) : IHubBitFile
    {
        public static TestBitFile OfWords(int words, int seed = 1) => new(BitFileBuilder.RandomPayload(words * 4, seed));
    }

    /// <summary>
    /// Records progress reports synchronously. <see cref="Progress{T}"/> posts
    /// them to a synchronization context, so they could arrive after the
    /// operation completes.
    /// </summary>
    internal sealed class RecordingProgress : IProgress<int>
    {
        public List<int> Reports { get; } = [];

        public void Report(int value)
        {
            lock (Reports)
            {
                Reports.Add(value);
            }
        }
    }
}
