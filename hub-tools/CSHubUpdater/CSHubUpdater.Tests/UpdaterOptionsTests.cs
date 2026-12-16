namespace CSHubUpdater.Tests
{
    public sealed class UpdaterOptionsTests
    {
        [Fact]
        public void NoArgumentsMeansNormalUpdate()
        {
            Assert.True(UpdaterOptions.TryParse([], out var options, out _));

            Assert.Equal(new UpdaterOptions(), options);
            Assert.Equal(string.Empty, options.TitleSuffix);
        }

        [Fact]
        public void ParsesBothSwitchesInAnyCase()
        {
            Assert.True(UpdaterOptions.TryParse(["--ALLOW-ANY-VERSION", "--external-power"], out var options, out _));

            Assert.True(options.PoweredExternally);
            Assert.True(options.AllowAnyFirmwareVersion);
            Assert.Equal(" (headstage powered externally, any firmware version allowed)", options.TitleSuffix);
        }

        [Fact]
        public void ParsesDriverAndHostIndex()
        {
            Assert.True(UpdaterOptions.TryParse(["--driver", "xillybus", "--host-index", "1"], out var options, out _));

            Assert.Equal("xillybus", options.Driver);
            Assert.Equal(1, options.HostIndex);
            Assert.Equal(" (driver xillybus, controller 1)", options.TitleSuffix);
        }

        [Fact]
        public void DefaultsToTheFirstRiffaController()
        {
            Assert.True(UpdaterOptions.TryParse([], out var options, out _));

            Assert.Equal("riffa", options.Driver);
            Assert.Equal(0, options.HostIndex);
        }

        [Theory]
        [InlineData("--host-index")]
        [InlineData("--host-index", "one")]
        [InlineData("--host-index", "-1")]
        [InlineData("--driver")]
        [InlineData("--driver", "--external-power")]
        public void RejectsASwitchWithoutAValidValue(params string[] args)
        {
            Assert.False(UpdaterOptions.TryParse(args, out _, out var error));

            Assert.Contains(args[0], error);
        }

        // A mistyped --external-power must not be ignored: the updater would
        // then power the port of a headstage that has its own supply
        [Theory]
        [InlineData("--external-powr")]
        [InlineData("-external-power")]
        [InlineData("external-power")]
        public void RejectsUnknownArguments(string arg)
        {
            Assert.False(UpdaterOptions.TryParse([arg], out _, out var error));

            Assert.Contains(arg, error);
            Assert.Contains("--external-power", error);
        }
    }
}
