namespace OnixHubUpdater.Tests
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

        // NB: The driver and host index are chosen in the window
        [Theory]
        [InlineData("--driver", "riffa")]
        [InlineData("--host-index", "1")]
        public void RejectsTheRemovedControllerSwitches(params string[] args)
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
