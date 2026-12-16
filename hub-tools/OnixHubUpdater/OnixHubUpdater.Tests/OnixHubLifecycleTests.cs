using static OnixHubUpdater.Tests.OnixHubTestHelpers;

namespace OnixHubUpdater.Tests
{
    public sealed class OnixHubLifecycleTests
    {
        const int PortFunctionOption = (int)oni.ONIXOption.PORTFUNC;

        [Theory]
        [InlineData(2, typeof(OnixHubHS64))]
        [InlineData(4, typeof(OnixHubRHS2116))]
        public async Task ChoosesPowerUpAlgorithmByHubId(ushort hubId, Type expected)
        {
            var fake = new FakeHub(hubId: hubId);

            using var hub = await Connect(fake);

            Assert.IsType(expected, hub);
        }

        [Fact]
        public async Task RejectsUnsupportedHubIdWithoutOpeningHardware()
        {
            bool opened = false;

            var ex = await Assert.ThrowsAsync<ArgumentException>(() => OnixHub.CreateFromHubInfoAsync(
                () => { opened = true; return new FakeHub(); }, 0, 99, new InstantTiming()));

            Assert.Equal("This updater does not support Hub ID 99.", ex.Message);
            Assert.False(opened);
        }

        [Fact]
        public async Task ReadsHubIdentity()
        {
            var fake = new FakeHub(hubId: 4) { HwRevision = 0x0201, FwVersion = 0x0005, SafeFwVersion = 0x0002 };

            using var hub = await Connect(fake);

            Assert.Equal(4, hub.HubId);
            Assert.Equal(0x0201, hub.HwRevision);
            Assert.Equal(0x0005, hub.FwVersion);
            Assert.Equal(0x0002, hub.SafeFwVersion);
            Assert.False(hub.SafeFirmware);
        }

        [Fact]
        public async Task ReportsHubRunningSafeFirmware()
        {
            var fake = new FakeHub(hubId: 4) { SafeFirmware = true };

            using var hub = await Connect(fake);

            Assert.True(hub.SafeFirmware);
            Assert.Equal(4, hub.HubId);
        }

        [Fact]
        public async Task RejectsHubThatReportsDifferentId()
        {
            // The file is for hub 4 (Rhs2116), but the headstage reports hub 2
            var fake = new FakeHub(hubId: 2);

            var ex = await Assert.ThrowsAsync<IOException>(() => Connect(fake, hubId: 4));

            Assert.StartsWith("The headstage is Headstage 64, not Headstage Rhs2116.", ex.Message);
            Assert.Equal(0u, fake.PortVoltageWrites[^1]);
            Assert.True(fake.IsDisposed);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public async Task AddressesTheSelectedPort(int portIndex)
        {
            var fake = new FakeHub(portIndex: portIndex);

            using var hub = await Connect(fake, portIndex);

            Assert.Equal(fake.HubId, hub.HubId);
        }

        [Fact]
        public async Task DisposePowersDownPortAndReleasesContext()
        {
            var fake = new FakeHub();
            var hub = await Connect(fake);

            hub.Dispose();

            Assert.Equal(0u, fake.PortVoltageWrites[^1]);
            Assert.Equal(0, fake.CustomOptions[PortFunctionOption]);
            Assert.True(fake.IsDisposed);
        }

        [Fact]
        public async Task DisposeReleasesContextWhenPowerDownFails()
        {
            var fake = new FakeHub();
            var hub = await Connect(fake);
            fake.PortWritesFail = true;

            hub.Dispose();

            Assert.True(fake.IsDisposed);
        }

        [Fact]
        public async Task ConnectFailureReportsOriginalErrorAndReleasesContext()
        {
            var fake = new FakeHub { PortWritesFail = true };

            var ex = await Assert.ThrowsAsync<FakeRegisterException>(() => Connect(fake));

            Assert.Equal("Port controller write failed.", ex.Message);
            Assert.True(fake.IsDisposed);
        }

        [Fact]
        public async Task RestartPowerCyclesAndRereadsFirmwareVersion()
        {
            var fake = new FakeHub { LocksAt = register => register >= 37 };
            using var hub = await Connect(fake);
            uint operating = fake.PortVoltageWrites[^1];
            fake.OnPowerUp = f => f.FwVersion = 0x0006;

            int writesBefore = fake.PortVoltageWrites.Count;
            int eventsBefore = fake.Events.Count;
            int refreshesBefore = fake.RefreshCount;

            await hub.RestartHeadstage();

            // Powers down for a second, then connects as before: power down
            // (ResetHardware) and the same power-up scan
            Assert.Equal(["pwr 0", "delay 1000"], fake.Events[eventsBefore..(eventsBefore + 2)]);
            uint[] restart = [0, 0, 0, 36, 0, 38, 0, operating];
            Assert.Equal(restart, fake.PortVoltageWrites[writesBefore..]);
            // Refreshes before and after powering up, as when connecting
            Assert.Equal(refreshesBefore + 2, fake.RefreshCount);
            Assert.Equal(0x0006, hub.FwVersion);
        }

        [Fact]
        public async Task RestartFailsWhenHeadstageDoesNotLinkAgain()
        {
            var fake = new FakeHub { LocksAt = register => register >= 37 };
            using var hub = await Connect(fake);
            fake.LocksAt = _ => false;

            var ex = await Assert.ThrowsAsync<IOException>(() => hub.RestartHeadstage());

            Assert.Equal("Unable to open hub", ex.Message);
            Assert.Equal(0u, fake.PortVoltageWrites[^1]);
        }

        // NB: LINKSTATE bit 0 is lock and bit 1 is parity pass
        [Theory]
        [InlineData(0u, false)]
        [InlineData(1u, true)]
        [InlineData(2u, false)]
        [InlineData(3u, true)]
        public async Task LinkCheckReadsTheLockBit(uint linkState, bool linkUp)
        {
            var fake = new FakeHub();
            using var hub = await Connect(fake);
            fake.LinkStateOverride = linkState;

            Assert.Equal(linkUp, hub.CheckLinkState());
        }

        [Theory]
        [InlineData(2, false)]
        [InlineData(4, true)]
        public async Task DeclaresWhetherHubTypeHasBackupImage(ushort hubId, bool hasBackupImage)
        {
            var fake = new FakeHub(hubId: hubId) { LocksAt = register => register >= 37 };
            using var hub = await Connect(fake);

            Assert.Equal(hasBackupImage, hub.HasBackupImage);
        }

        [Fact]
        public async Task RestartClearsStuckProgrammerSoTheWriteSucceeds()
        {
            var fake = new FakeHub { LocksAt = register => register >= 37 };
            using var hub = await Connect(fake);
            var file = TestBitFile.OfWords(40);
            fake.BusyAtStart = true;
            await Assert.ThrowsAsync<ProgrammerBusyException>(() => hub.UpdateFirmware(file, new RecordingProgress()));

            // The hub starts its backup image, with a fresh programmer
            fake.OnPowerUp = f =>
            {
                f.BusyAtStart = false;
                f.SafeFirmware = true;
            };
            await hub.RestartHeadstage();
            await hub.UpdateFirmware(file, new RecordingProgress());

            Assert.True(hub.SafeFirmware);
            Assert.Equal(System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(file.Data.Span).ToArray(), fake.Flash);
        }

        static Task<OnixHub> ConnectPoweredExternally(FakeHub fake)
            => OnixHub.CreateFromHubInfoAsync(() => fake, 0, fake.HubId, new InstantTiming(fake), poweredExternally: true);

        [Theory]
        [InlineData(2)]
        [InlineData(4)]
        public async Task ExternallyPoweredHeadstageIsNeverPoweredByThePort(ushort hubId)
        {
            var fake = new FakeHub(hubId: hubId) { ExternalSupply = true };

            using (var hub = await ConnectPoweredExternally(fake))
            {
                await hub.UpdateFirmware(TestBitFile.OfWords(40), new RecordingProgress());
                Assert.True(hub.PoweredExternally);
                Assert.Equal(hubId, hub.HubId);
            }

            Assert.All(fake.PortVoltageWrites, v => Assert.Equal(0u, v));
        }

        [Fact]
        public async Task ExternallyPoweredHeadstageCannotBeRestarted()
        {
            var fake = new FakeHub { ExternalSupply = true };
            using var hub = await ConnectPoweredExternally(fake);

            await Assert.ThrowsAsync<InvalidOperationException>(() => hub.RestartHeadstage());

            Assert.All(fake.PortVoltageWrites, v => Assert.Equal(0u, v));
        }

        [Fact]
        public async Task ExternallyPoweredHeadstageFailsWhenLinkIsDown()
        {
            var fake = new FakeHub();

            var ex = await Assert.ThrowsAsync<IOException>(() => ConnectPoweredExternally(fake));

            Assert.Contains("externally powered", ex.Message);
            Assert.All(fake.PortVoltageWrites, v => Assert.Equal(0u, v));
        }
    }
}
