using static OnixHubUpdater.Tests.OnixHubTestHelpers;

namespace OnixHubUpdater.Tests
{
    public class LinkTestTests
    {
        [Fact]
        public async Task PassesOnAHealthyLink()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);

            var result = await hub.TestLink();

            Assert.True(result.Duration >= TimeSpan.FromMilliseconds(hub.LinkTestMs));
            Assert.True(result.Operations > 0);
        }

        [Theory]
        [InlineData(2, 40)]
        [InlineData(4, 20)]
        public async Task RunsLongerForHubsWithoutBackupImage(ushort hubId, int linkTestMs)
        {
            var fake = new FakeHub(hubId: hubId) { LocksAt = register => register >= 37 };
            using var hub = await Connect(fake);

            Assert.Equal(linkTestMs, hub.LinkTestMs);
        }

        [Fact]
        public async Task ReportsTimeRemaining()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            var remaining = new RecordingTimeProgress();

            await hub.TestLink(remaining);

            Assert.NotEmpty(remaining.Reports);
            Assert.All(remaining.Reports, left => Assert.True(left <= TimeSpan.FromMilliseconds(hub.LinkTestMs)));
        }

        [Fact]
        public async Task FailsWhenLinkLosesLock()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            fake.AlterRead = AfterReads(5, (uint)OnixHub.ControlRegisterAddress.LINKSTATE, _ => 0);

            var ex = await Assert.ThrowsAsync<LinkTestException>(() => hub.TestLink());

            Assert.Contains("lost lock", ex.Message);
        }

        [Fact]
        public async Task FailsWhenConstantRegisterChanges()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            fake.AlterRead = AfterReads(5, (uint)OnixHub.HubRegisterAddress.HWREV, value => value + 1);

            var ex = await Assert.ThrowsAsync<LinkTestException>(() => hub.TestLink());

            Assert.Contains("HWREV", ex.Message);
        }

        [Fact]
        public async Task FailsOnRegisterAccessError()
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            fake.AlterRead = AfterReads(5, (uint)OnixHub.HubRegisterAddress.FWVER,
                _ => throw new FakeRegisterException("Read failed."));

            var ex = await Assert.ThrowsAsync<LinkTestException>(() => hub.TestLink());

            Assert.Contains("register operations: Read failed.", ex.Message);
        }

        /// <summary>
        /// Leaves the first reads of a register alone, then changes the value
        /// of each later one.
        /// </summary>
        static Func<uint, uint, uint, uint> AfterReads(int reads, uint registerAddress, Func<uint, uint> alter)
        {
            int seen = 0;
            return (device, address, value) =>
                address == registerAddress && ++seen > reads ? alter(value) : value;
        }

        sealed class RecordingTimeProgress : IProgress<TimeSpan>
        {
            public List<TimeSpan> Reports { get; } = [];

            public void Report(TimeSpan value)
            {
                lock (Reports)
                {
                    Reports.Add(value);
                }
            }
        }
    }
}
