namespace OnixHubUpdater.Tests
{
    /// <summary>
    /// Opens real contexts with liboni's test driver, which can fail in the
    /// ways hardware does, to check the errors that reach the user.
    /// </summary>
    public sealed class OniTestDriverTests
    {
        const string TestDriver = "test";
        const uint Rhs2116 = 4;

        // Host indices with special meaning to the test driver
        const int InitFailureIndex = 129;
        const int RepeatedDeviceIndex = 130;

        // ONI error codes (onidefs.h)
        const int ONI_ERETRIG = -13;
        const int ONI_EINIT = -22;
        const int ONI_EDEVIDXREPEAT = -26;

        [Fact]
        public async Task ReportsMissingDriver()
        {
            await Assert.ThrowsAsync<InvalidProgramException>(
                () => OnixHub.CreateFromHubInfoAsync("no-such-driver", 0, 0, Rhs2116));
        }

        [Fact]
        public async Task ReportsHardwareInitializationFailure()
        {
            var ex = await Assert.ThrowsAsync<oni.ONIException>(
                () => OnixHub.CreateFromHubInfoAsync(TestDriver, InitFailureIndex, 0, Rhs2116));

            Assert.Equal(ONI_EINIT, ex.Number);
        }

        [Fact]
        public async Task ReleasesHostIndexWhenDeviceTableIsInvalid()
        {
            var first = await Assert.ThrowsAsync<oni.ONIException>(
                () => OnixHub.CreateFromHubInfoAsync(TestDriver, RepeatedDeviceIndex, 0, Rhs2116));
            var second = await Assert.ThrowsAsync<oni.ONIException>(
                () => OnixHub.CreateFromHubInfoAsync(TestDriver, RepeatedDeviceIndex, 0, Rhs2116));

            Assert.Equal(ONI_EDEVIDXREPEAT, first.Number);
            // Not ONI_ERETRIG: the failed context released the host index
            Assert.Equal(ONI_EDEVIDXREPEAT, second.Number);
        }

        [Fact]
        public async Task ReportsHostIndexHeldByAnotherProgram()
        {
            using var other = new oni.Context(TestDriver, 0);

            var ex = await Assert.ThrowsAsync<oni.ONIException>(
                () => OnixHub.CreateFromHubInfoAsync(TestDriver, 0, 0, Rhs2116));

            Assert.Equal(ONI_ERETRIG, ex.Number);
        }
    }
}
