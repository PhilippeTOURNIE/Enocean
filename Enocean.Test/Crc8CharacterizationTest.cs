using Enocean.Core;
using System.Text;

namespace Enocean.Test
{
    /// <summary>
    /// Freezes <see cref="CRC8.Calc"/> before the optimisation of the frame splitting.
    /// </summary>
    [TestClass]
    [TestCategory("PERF-202612231506")]
    public class Crc8CharacterizationTest
    {
        [TestMethod, TestCategory("AC14")]
        [DataRow(new byte[] { 0x00, 0x0A, 0x07, 0x01 }, 0xEB, DisplayName = "radio header")]
        [DataRow(new byte[] { 0x00, 0x0F, 0x07, 0x01 }, 0x2B, DisplayName = "VLD header")]
        [DataRow(new byte[] { 0x00, 0x01, 0x00, 0x05 }, 0x70, DisplayName = "command header")]
        [DataRow(new byte[] { 0x00, 0x05, 0x00, 0x02 }, 0xCE, DisplayName = "response header")]
        [DataRow(new byte[] { 0x08 }, 0x38, DisplayName = "CO_RD_IDBASE data")]
        [DataRow(new byte[] { 0x00, 0xFF, 0x87, 0xCA, 0x00 }, 0xA3, DisplayName = "response data")]
        public void Calc_ReferenceFrame_ReturnsTheReferenceValue(byte[] message, int expected)
        {
            Assert.AreEqual((byte)expected, CRC8.Calc(message));
        }

        [TestMethod, TestCategory("AC14")]
        public void Calc_StandardCheckString_ReturnsF4()
        {
            Assert.AreEqual((byte)0xF4, CRC8.Calc(Encoding.ASCII.GetBytes("123456789")));
        }

        [TestMethod, TestCategory("AC14")]
        public void Calc_EmptyArray_ReturnsZero()
        {
            Assert.AreEqual((byte)0, CRC8.Calc(Array.Empty<byte>()));
        }

        [TestMethod, TestCategory("AC14")]
        public void Calc_EveryByteValue_MatchesThePolynomial()
        {
            for (var value = 0; value <= byte.MaxValue; value++)
            {
                byte[] message = [(byte)value];

                Assert.AreEqual(Esp3.Crc(message), CRC8.Calc(message), $"byte {value:X2}");
            }
        }

        [TestMethod, TestCategory("AC14")]
        public void Calc_SeededMessages_MatchThePolynomialAndAreNotModified()
        {
            for (var length = 0; length <= 512; length++)
            {
                // Arrange
                var message = Esp3.Random(length, length);
                byte[] copy = [.. message];

                // Act
                var crc = CRC8.Calc(message);

                // Assert
                Assert.AreEqual(Esp3.Crc(copy), crc, $"length {length}");
                CollectionAssert.AreEqual(copy, message);
            }
        }

        [TestMethod, TestCategory("AC14")]
        public void Calc_NullArray_ThrowsNullReferenceException()
        {
            Assert.ThrowsExactly<NullReferenceException>(() => CRC8.Calc((byte[])null!));
        }
    }
}
