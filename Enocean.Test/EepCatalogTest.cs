using Enocean.Core.Constants;
using Enocean.Core.EEps;
using Enocean.Core.Packets;
using System.Text;

namespace Enocean.Test
{
    /// <summary>
    /// The profile catalogue ships with the library (rule R2): the launch directory does not matter,
    /// and an unreadable catalogue is reported, never turned into an empty result.
    /// </summary>
    [TestClass]
    public class EepCatalogTest
    {
        // A5-02-05 temperature telegram of AC1, raw TMP = 0x55.
        private static readonly byte[] TemperatureFrame =
        {
            0x55, 0x00, 0x0A, 0x07, 0x01, 0xEB,
            0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00,
            0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00,
            0x75
        };

        [TestMethod, TestCategory("AC2"), TestCategory("UC2-nominal")]
        public void AC2_UC2_ParseEep_FromEmptyDirectory_ReturnsRawTemperature()
        {
            RunFromTemporaryDirectory(catalogInDirectory: null, () =>
            {
                // Arrange
                var core = new IsolatedCore();

                // Act
                var values = core.Decode(TemperatureFrame, 0x02, 0x05);

                // Assert
                Assert.AreEqual("85", values.GetValueOrDefault("TMP"));
            });
        }

        [TestMethod, TestCategory("UC2-A1")]
        public void UC2_A1_ParseEep_DifferentEepXmlInDirectory_UsesShippedCatalogue()
        {
            RunFromTemporaryDirectory(catalogInDirectory: "<telegrams />", () =>
            {
                // Arrange
                var core = new IsolatedCore();

                // Act
                var values = core.Decode(TemperatureFrame, 0x02, 0x05);

                // Assert
                Assert.AreEqual("85", values.GetValueOrDefault("TMP"));
            });
        }

        [TestMethod, TestCategory("UC2-A2")]
        public void UC2_A2_ParseEep_TwoSimultaneousLoads_BothReturnRawTemperature()
        {
            RunFromTemporaryDirectory(catalogInDirectory: null, () =>
            {
                // Arrange: two contexts, so two catalogues, each loaded by its first decoding.
                var cores = new[] { new IsolatedCore(), new IsolatedCore() };
                using var start = new Barrier(cores.Length);

                // Act
                var decodings = cores
                    .Select(core => Task.Factory.StartNew(
                        () =>
                        {
                            start.SignalAndWait();
                            return core.Decode(TemperatureFrame, 0x02, 0x05).GetValueOrDefault("TMP");
                        },
                        CancellationToken.None,
                        TaskCreationOptions.LongRunning,
                        TaskScheduler.Default))
                    .ToArray();
                Task.WaitAll(decodings);

                // Assert
                CollectionAssert.AreEqual(new[] { "85", "85" }, decodings.Select(d => d.Result).ToArray());
            });
        }

        [TestMethod, TestCategory("AC3"), TestCategory("UC2-E1")]
        public void UC2_E1_ParseEep_TruncatedCatalogue_ThrowsNamingEepXml()
        {
            // Arrange
            var packet = TruncatedCataloguePacket.Create();

            // Act
            var error = Assert.ThrowsExactly<InvalidDataException>(() => packet.ParseEEP(0x02, 0x05));

            // Assert
            StringAssert.Contains(error.Message, "EEP.xml");
            Assert.IsNotNull(error.InnerException);
            Assert.AreEqual(0, packet.Parsed.Count);
        }

        [TestMethod, TestCategory("AC3"), TestCategory("UC2-E1")]
        public void UC2_E1_ParseEep_TruncatedCatalogueWithoutProfile_ThrowsNamingEepXml()
        {
            // Arrange
            var packet = TruncatedCataloguePacket.Create();

            // Act
            var error = Assert.ThrowsExactly<InvalidDataException>(() => packet.ParseEEP());

            // Assert
            StringAssert.Contains(error.Message, "EEP.xml");
        }

        [TestMethod, TestCategory("UC3-E2")]
        public void UC3_E2_DiscoverFromRorg_TruncatedCatalogue_ThrowsForBothOverloads()
        {
            // Arrange
            var packet = TruncatedCataloguePacket.Create();

            // Act
            var byRorg = Assert.ThrowsExactly<InvalidDataException>(() => packet.EEPObject.DiscoverFromRorg(RORG.RPS));
            var byProfile = Assert.ThrowsExactly<InvalidDataException>(() => packet.EEPObject.DiscoverFromRorg(RORG.RPS, 0x01, 0x01));

            // Assert
            StringAssert.Contains(byRorg.Message, "EEP.xml");
            StringAssert.Contains(byProfile.Message, "EEP.xml");
        }

        [TestMethod, TestCategory("UC4-E1")]
        public void UC4_E1_SelectEep_TruncatedCatalogue_ThrowsAndBuildsNothing()
        {
            // Arrange
            var packet = TruncatedCataloguePacket.Create();
            var data = packet.Data.ToList();

            // Act
            var selection = Assert.ThrowsExactly<InvalidDataException>(() => packet.SelectEEP(0x02, 0x05));
            var writing = Assert.ThrowsExactly<InvalidDataException>(
                () => packet.SetEEP(new Dictionary<string, object> { ["TMP"] = 26.6667 }));

            // Assert
            StringAssert.Contains(selection.Message, "EEP.xml");
            StringAssert.Contains(writing.Message, "EEP.xml");
            CollectionAssert.AreEqual(data, packet.Data);
        }

        [TestMethod, TestCategory("UC2-E1")]
        [DataRow(null, DisplayName = "absent")]
        [DataRow("<telegrams />", DisplayName = "without telegram")]
        public void UC2_E1_Load_UnreadableContent_ThrowsNamingEepXml(string? content)
        {
            // Arrange
            using var stream = content is null ? null : new MemoryStream(Encoding.UTF8.GetBytes(content));

            // Act
            var error = Assert.ThrowsExactly<InvalidDataException>(() => EepCatalog.Load(stream!));

            // Assert
            StringAssert.Contains(error.Message, "EEP.xml");
        }

        /// <summary>
        /// AC1 telegram whose packet reads a truncated catalogue.
        /// </summary>
        private sealed class TruncatedCataloguePacket : RadioPacket
        {
            private TruncatedCataloguePacket(List<byte> data, List<byte> optional) : base(PACKET.RADIO_ERP1, data, optional)
            {
                m_EEP = new EEP(
                    new Lazy<EepCatalog>(() => EepCatalog.Load(
                        new MemoryStream(Encoding.UTF8.GetBytes("<telegrams><telegram rorg=\"0xA5\">")))),
                    null);
            }

            public static TruncatedCataloguePacket Create()
            {
                var data = TemperatureFrame.Skip(6).Take(10).ToList();
                var optional = TemperatureFrame.Skip(16).Take(7).ToList();
                return new TruncatedCataloguePacket(data, optional);
            }
        }

        private static void RunFromTemporaryDirectory(string? catalogInDirectory, Action test)
        {
            var previous = Directory.GetCurrentDirectory();
            var directory = Directory.CreateTempSubdirectory("enocean-eep-");
            try
            {
                if (catalogInDirectory is not null)
                {
                    File.WriteAllText(Path.Combine(directory.FullName, "EEP.xml"), catalogInDirectory);
                }

                Directory.SetCurrentDirectory(directory.FullName);
                test();
            }
            finally
            {
                Directory.SetCurrentDirectory(previous);
                directory.Delete(recursive: true);
            }
        }
    }
}
