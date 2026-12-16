namespace OnixHubUpdater.Tests
{
    public class HubTypesTests
    {
        [Theory]
        [InlineData(2, "Headstage 64")]
        [InlineData(4, "Headstage Rhs2116")]
        [InlineData(99, "Hub ID 99")]
        public void NamesHubTypes(uint hubId, string name)
        {
            Assert.Equal(name, HubTypes.Name(hubId));
        }

        [Fact]
        public void FindsTheHubClassForEachSupportedId()
        {
            Assert.Equal(typeof(OnixHubHS64), HubTypes.Find(2));
            Assert.Equal(typeof(OnixHubRHS2116), HubTypes.Find(4));
            Assert.Null(HubTypes.Find(99));
            Assert.False(HubTypes.IsSupported(99));
        }

        [Theory]
        [InlineData(0x0300, "3.0")]
        [InlineData(0x0005, "0.5")]
        [InlineData(0x0103, "1.3")]
        [InlineData(0x0A0C, "10.12")]
        public void FormatsVersionsAsMajorDotMinor(ushort version, string text)
        {
            Assert.Equal(text, HubTypes.FormatVersion(version));
        }
    }
}
