using static CSHubUpdater.Tests.OnixHubTestHelpers;

namespace CSHubUpdater.Tests
{
    /// <summary>
    /// The per-headstage power-up algorithms were tuned on hardware. These
    /// tests pin down the port voltages they apply today, so that any change
    /// to them is deliberate.
    /// </summary>
    public sealed class OnixHubPowerUpTests
    {
        // Each connection starts by powering the port down (ResetHardware)
        const uint Reset = 0;

        [Fact]
        public async Task Rhs2116ScansUpUntilLockThenAddsTwoVolts()
        {
            var fake = new FakeHub(hubId: 4) { LocksAt = register => register >= 37 };

            using var hub = await Connect(fake);

            // Each step powers down for 500 ms before applying the next voltage
            Assert.Equal([Reset, 0, 33, 0, 35, 0, 37, 0, 57], fake.PortVoltageWrites);
            Assert.Equal(5.7, hub.Voltage, precision: 6);
        }

        [Fact]
        public async Task Rhs2116FailsWhenItNeverLocks()
        {
            var fake = new FakeHub(hubId: 4) { LocksAt = _ => false };

            var ex = await Assert.ThrowsAsync<IOException>(() => Connect(fake));

            Assert.Equal("Unable to open hub", ex.Message);
            // The scan stops at 4.3 V: 4.5 V is past the 4.4 V limit
            Assert.Equal([Reset, 0, 33, 0, 35, 0, 37, 0, 39, 0, 41, 0, 43, 0, 0], fake.PortVoltageWrites);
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
        /// The scan steps down from 6.5 V by subtracting 0.2 V, and the
        /// register is written by truncating volts × 10. Rounding error makes
        /// every step from 5.9 V down apply 0.1 V less than intended (58, not
        /// 59), and the scan never reaches 3.3 V. The final voltage is
        /// computed from the intended value, not the one applied.
        /// </remarks>
        [Theory]
        [InlineData(39u, 38u, 74u)]
        [InlineData(45u, 44u, 82u)]
        [InlineData(57u, 56u, 99u)]
        public async Task Hs64ScansDownUntilLockIsLostThenScalesVoltage(uint lowestLockingRegister, uint firstFailingRegister, uint finalRegister)
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = register => register >= lowestLockingRegister };

            using var hub = await Connect(fake);

            uint[] scan = [65, 63, 61, 58, 56, 54, 52, 50, 48, 46, 44, 42, 40, 38, 36, 34];
            var scanned = scan.TakeWhile(r => r >= lowestLockingRegister).Append(firstFailingRegister);
            uint[] expected = [Reset, 0, 100, .. scanned, 33, 0, finalRegister];
            Assert.Equal(expected, fake.PortVoltageWrites);
        }

        /// <remarks>
        /// When lock is lost above about 5.7 V, the scaled voltage exceeds the
        /// 10 V limit in SetVoltage, and the connection fails with that error
        /// rather than a link error.
        /// </remarks>
        [Fact]
        public async Task Hs64FailsWithVoltageLimitErrorWhenLockIsLostAboveFivePointSevenVolts()
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = register => register >= 60 };

            var ex = await Assert.ThrowsAsync<ArgumentException>(() => Connect(fake));

            Assert.Equal("Hub voltage must be between 0 and 10", ex.Message);
            Assert.Equal(0u, fake.PortVoltageWrites[^1]);
            Assert.True(fake.IsDisposed);
        }

        [Fact]
        public async Task Hs64UsesLowestScanVoltageWhenLockIsNeverLost()
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = _ => true };

            using var hub = await Connect(fake);

            // 3.3 V × 1.4 + 2.0 V
            Assert.Equal(66u, fake.PortVoltageWrites[^1]);
        }

        [Fact]
        public async Task Hs64ChargePulseIsTenVoltsForTenMilliseconds()
        {
            var fake = new FakeHub(hubId: 2) { LocksAt = register => register >= 39 };

            using var hub = await Connect(fake);

            int charge = fake.Events.IndexOf("pwr 100");
            Assert.Equal(["pwr 0", "sleep 1000", "pwr 100", "sleep 10", "pwr 65"], fake.Events[(charge - 2)..(charge + 3)]);
            Assert.Single(fake.Events, e => e == "pwr 100");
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
    }
}
