using static OnixHubUpdater.Tests.OnixHubTestHelpers;

namespace OnixHubUpdater.Tests
{
    /// <summary>
    /// The per-headstage power-up algorithms were tuned on hardware. These
    /// tests pin down the port voltages they apply, so that any change to
    /// them is deliberate.
    /// </summary>
    public sealed class OnixHubPowerUpTests
    {
        // Each connection starts by powering the port down (ResetHardware)
        const uint Reset = 0;

        [Fact]
        public async Task Rhs2116ScansUpUntilLockThenAddsTwoVolts()
        {
            var fake = new FakeHub(hubId: 4) { LocksAt = register => register >= 38 };

            using var hub = await Connect(fake);

            // Each step powers down for 500 ms before applying the next voltage
            Assert.Equal([Reset, 0, 36, 0, 38, 0, 58], fake.PortVoltageWrites);
            Assert.Equal(5.8, hub.Voltage);
        }

        [Fact]
        public async Task Rhs2116FailsWhenItNeverLocks()
        {
            var fake = new FakeHub(hubId: 4) { LocksAt = _ => false };

            var ex = await Assert.ThrowsAsync<IOException>(() => Connect(fake));

            Assert.Equal("Unable to open hub", ex.Message);
            // The scan includes 4.8 V, which accumulating 0.2 V steps skipped
            Assert.Equal([Reset, 0, 36, 0, 38, 0, 40, 0, 42, 0, 44, 0, 46, 0, 48, 0, 0], fake.PortVoltageWrites);
            Assert.True(fake.IsDisposed);
        }

        [Fact]
        public async Task Rhs2116FailsWhenLinkIsLostAtOperatingVoltage()
        {
            var fake = new FakeHub(hubId: 4) { LocksAt = register => register is >= 35 and < 50 };

            await Assert.ThrowsAsync<IOException>(() => Connect(fake));

            Assert.Equal(0u, fake.PortVoltageWrites[^1]);
            Assert.True(fake.IsDisposed);
        }

        /// <remarks>
        /// The scan steps down from 6.5 V to 3.3 V in 0.2 V steps. When the
        /// link drops, the operating voltage is 1.4 × the voltage where it
        /// dropped + 2.0 V, rounded to the port's 0.1 V resolution.
        /// </remarks>
        [Theory]
        [InlineData(39u, 37u, 72u)] // 1.4 × 3.7 V + 2.0 V = 7.18 V
        [InlineData(45u, 43u, 80u)] // 1.4 × 4.3 V + 2.0 V = 8.02 V
        [InlineData(58u, 57u, 100u)] // 1.4 × 5.7 V + 2.0 V = 9.98 V
        public async Task Hs64ScansDownUntilLinkDropsThenScalesVoltage(uint lowestLockingRegister, uint droppedAtRegister, uint finalRegister)
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = register => register >= lowestLockingRegister };

            using var hub = await Connect(fake);

            uint[] scan = [65, 63, 61, 59, 57, 55, 53, 51, 49, 47, 45, 43, 41, 39, 37, 35, 33];
            var scanned = scan.TakeWhile(r => r >= lowestLockingRegister).Append(droppedAtRegister);
            uint[] expected = [Reset, 0, 100, .. scanned, 33, 0, finalRegister];
            Assert.Equal(expected, fake.PortVoltageWrites);
            // The reported voltage is the one applied
            Assert.Equal(finalRegister / 10.0, hub.Voltage, precision: 6);
        }

        [Fact]
        public async Task Hs64RefusesOperatingVoltageAboveTenVolts()
        {
            // Drops at 5.9 V: 1.4 × 5.9 V + 2.0 V = 10.26 V
            var fake = new FakeHub(hubId: 2) { LocksAt = register => register >= 60 };

            var ex = await Assert.ThrowsAsync<IOException>(() => Connect(fake));

            Assert.Contains("lost its link at 5.9 V", ex.Message);
            Assert.Contains("10.3 V", ex.Message);
            Assert.DoesNotContain(fake.PortVoltageWrites, v => v > 100);
            Assert.Equal(0u, fake.PortVoltageWrites[^1]);
            Assert.True(fake.IsDisposed);
        }

        [Fact]
        public async Task Hs64ScalesFromOneStepBelowMinimumWhenLinkNeverDrops()
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = _ => true };

            using var hub = await Connect(fake);

            // The scan ends at 3.3 V, then scales from one step below it:
            // 1.4 × 3.1 V + 2.0 V = 6.34 V
            Assert.Equal([33u, 33u, 0u, 63u], fake.PortVoltageWrites[^4..]);
        }

        [Fact]
        public async Task Hs64ChargePulseIsTenVoltsForTenMilliseconds()
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = register => register >= 39 };

            using var hub = await Connect(fake);

            int charge = fake.Events.IndexOf("pwr 100");
            Assert.Equal(["pwr 0", "delay 1000", "pwr 100", "sleep 10", "pwr 65"], fake.Events[(charge - 2)..(charge + 3)]);
            Assert.Single(fake.Events, e => e == "pwr 100");
        }

        // NB: Headstage 64 does not start reliably after a shorter off period,
        // because of a flaw in its hardware design. Confirmed on hardware.
        [Fact]
        public async Task Hs64StaysOffForFiveSecondsBeforeTheOperatingVoltage()
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = register => register >= 39 };

            using var hub = await Connect(fake);

            Assert.Equal(["pwr 0", "delay 5000", $"pwr {fake.PortVoltageWrites[^1]}"], fake.Events[^4..^1]);
        }

        [Fact]
        public async Task Hs64FailsWhenItDoesNotLockAtMaximumVoltage()
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = _ => false };

            var ex = await Assert.ThrowsAsync<IOException>(() => Connect(fake));

            Assert.Equal("Unable to open hub", ex.Message);
            Assert.Equal(0u, fake.PortVoltageWrites[^1]);
            Assert.True(fake.IsDisposed);
        }

        [Fact]
        public async Task FixedVoltageAppliesRequestedVoltage()
        {
            var fake = new FakeHub(hubId: 4);

            using var hub = await OnixHub.CreateFromVoltageAsync(() => fake, 0, 5.5, new InstantTiming(fake));

            Assert.Equal([Reset, 55], fake.PortVoltageWrites);
            Assert.Equal(5.5, hub.Voltage);
        }

        [Fact]
        public async Task RoundsVoltageToNearestTenth()
        {
            var fake = new FakeHub(hubId: 4);

            // What 6.5 V less 0.2 V three times comes to in floating point
            using var hub = await OnixHub.CreateFromVoltageAsync(() => fake, 0, 5.8999999999999995, new InstantTiming(fake));

            Assert.Equal(59u, fake.PortVoltageWrites[^1]);
        }
    }
}
