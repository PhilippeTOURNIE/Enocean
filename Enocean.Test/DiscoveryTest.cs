namespace Enocean.Test
{
    /// <summary>
    /// Current discovery results, always asked to the first packet of an isolated context.
    /// </summary>
    [TestClass]
    public class DiscoveryTest
    {
        private const int Rps = 0xF6;
        private const int Msc = 0xD1; // RORG absent from EEP.xml

        [TestMethod]
        public void UC3_DiscoverFromRorg_FirstPacketKnownRorg_ReturnsDescriptionsByFuncAndType()
        {
            // Arrange
            var core = new IsolatedCore();
            var packet = core.NewPacket();

            // Act
            var result = core.Discover(packet, Rps);

            // Assert
            Assert.IsNotNull(result);
            var actual = result
                .SelectMany(func => func.Value.Select(type => $"{func.Key}/{type.Key}={type.Value}"))
                .OrderBy(line => line, StringComparer.Ordinal)
                .ToList();
            CollectionAssert.AreEqual(
                new List<string>
                {
                    "0x01/0x01=Push Button",
                    "0x02/0x01=Light and Blind Control - Application Style 1",
                    "0x02/0x02=Light and Blind Control - Application Style 2",
                    "0x05/0x01=Liquid Leakage Sensor (mechanic harvester)",
                    "0x05/0x02=Smoke Detector",
                    "0x10/0x00=Window Handle",
                },
                actual);
        }

        [TestMethod]
        public void UC3_DiscoverFromRorg_FirstPacketKnownProfile_ReturnsFuncAndTypeDescriptions()
        {
            // Arrange
            var core = new IsolatedCore();
            var packet = core.NewPacket();

            // Act
            var result = core.Discover(packet, Rps, 0x01, 0x01);

            // Assert
            Assert.AreEqual("Switch Buttons  Push Button", result);
        }

        [TestMethod]
        public void UC3_DiscoverFromRorg_FirstPacketUnknownTypeOfKnownFunc_ReturnsFuncDescriptionOnly()
        {
            // Arrange
            var core = new IsolatedCore();
            var packet = core.NewPacket();

            // Act
            var result = core.Discover(packet, Rps, 0x01, 0x7F);

            // Assert
            Assert.AreEqual("Switch Buttons  ", result);
        }

        [TestMethod, TestCategory("UC3-E1")]
        public void UC3_E1_DiscoverFromRorg_UnknownRorg_ReturnsNullForBothOverloads()
        {
            // Arrange
            var core = new IsolatedCore();
            var packet = core.NewPacket();

            // Act
            var byRorg = core.Discover(packet, Msc);
            var byProfile = core.Discover(packet, Msc, 0x01, 0x01);

            // Assert
            Assert.IsNull(byRorg);
            Assert.IsNull(byProfile);
            // Same packet, so the null results do not come from a catalogue that was not loaded.
            Assert.IsNotNull(core.Discover(packet, Rps));
        }

        [TestMethod, TestCategory("UC3-E1")]
        public void UC3_E1_DiscoverFromRorg_UnknownFunc_ReturnsNull()
        {
            // Arrange
            var core = new IsolatedCore();
            var packet = core.NewPacket();

            // Act
            var result = core.Discover(packet, Rps, 0x7F, 0x01);

            // Assert
            Assert.IsNull(result);
            Assert.IsNotNull(core.Discover(packet, Rps, 0x01, 0x01));
        }
    }
}
