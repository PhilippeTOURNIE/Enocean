using Enocean.Core.Packets;
using Microsoft.Extensions.Logging;
using System.IO.Ports;

namespace Enocean.Core.Communicators
{
    public class SerialCommunicator : Communicator
    {
        string _port = string.Empty;
        SerialPort _serialPort;

        /// <summary>
        /// Longest silence between two bytes of a frame (ESP3 specification V1.24, section 1.6.4).
        /// </summary>
        internal static readonly TimeSpan InterByteTimeout = TimeSpan.FromMilliseconds(100);

        /// <summary>
        /// When the last parsing ended, leaving at most one incomplete frame in the buffer.
        /// </summary>
        private long? _incompleteSince;

        /// <summary>
        /// Communicator on a serial port. With a callback, <see cref="Communicator.TeachIn"/> is false until set
        /// to true.
        /// </summary>
        public SerialCommunicator(string port = "/dev/ttyAMA0", Action<Packet>? callback = null, ILogger? logger = null) : base(callback)
        {
            // Initialize serial port
            this.logger = logger;
            Packet.SetLogger(logger);
            _serialPort = new SerialPort(port, 57600)
            {
                Handshake = Handshake.None
            };
            _serialPort.DataReceived += _serialPort_DataReceived;
        }

        private void _serialPort_DataReceived(object sender, SerialDataReceivedEventArgs ee)
        {
            HandleDataReceived();
        }

        /// <summary>
        /// Reads the available bytes and parses them. A read error closes the port and stops the communicator.
        /// </summary>
        protected void HandleDataReceived()
        {
            byte[] received = [];
            // Read chars from serial port as hex numbers
            try
            {
                received = ReadAvailable();
                // After the read, which waits when nothing is available: that wait is silence too.
                DiscardFrameCutBySilence();
                this._Buffer.AddRange(received);
            }
            catch (Exception e)
            {
                logger?.LogError($"Serial port exception! (device disconnected or multiple access on port?) {e.Message}");
                CloseConnection();
                Stop();
            }

            // Unknown while parsing: if the callback throws, complete frames may remain and must not be discarded.
            _incompleteSince = null;
            // Here and not while parsing: the same bytes may be parsed many times.
            if (received.Length > 0 && logger?.IsEnabled(LogLevel.Information) == true)
            {
                logger.LogInformation(Utils.ToHexString(received.ToList()));
            }

            Parse();
            // Taken after the callbacks: their duration is not silence.
            _incompleteSince = TimeProvider.GetTimestamp();
        }

        private void DiscardFrameCutBySilence()
        {
            if (_Buffer.Count == 0 || _incompleteSince is not { } since)
            {
                return;
            }

            var silence = TimeProvider.GetElapsedTime(since);
            if (silence > InterByteTimeout)
            {
                logger?.LogWarning("Incomplete frame discarded: {ByteCount} bytes, then {Silence} ms of silence", _Buffer.Count, (long)silence.TotalMilliseconds);
                _Buffer.Clear();
                _resynchronizing = true;
            }
        }

        /// <summary>
        /// Reads the bytes available on the link; the serial port unless overridden.
        /// </summary>
        protected virtual byte[] ReadAvailable()
        {
            byte[] bt = new byte[_serialPort.ReadBufferSize];

            var nbBytes = _serialPort.Read(bt, 0, _serialPort.ReadBufferSize);
            return bt[..nbBytes];
        }

        /// <summary>
        /// Writes a built frame to the link; the serial port unless overridden.
        /// </summary>
        protected virtual void WriteFrame(byte[] frame)
        {
            _serialPort.Write(frame, 0, frame.Length);
        }

        public bool OpenConnection()
        {
            if (!_serialPort.IsOpen)
            {
                _serialPort.Open();
                logger?.LogInformation("SerialCommunicator connected");
            }

            return _serialPort.IsOpen;
        }
        public void CloseConnection()
        {
            _serialPort?.Close();
        }

        public void Run()
        {
            logger?.LogInformation("SerialCommunicator started");
            while (!StopFlag)
            {
                // If there's messages in transmit queue
                // send them
                var packet = TakeFromSendQueue();
                if (packet is null)
                {
                    WaitForPacket();
                    continue;
                }

                try
                {
                    var msg = packet.Build().ToArray();
                    logger?.LogInformation($"send -> {Utils.ToHexString(msg.ToList())}");
                    WriteFrame(msg);
                    ConfirmWritten(packet);
                }
                catch (Exception e)
                {
                    logger?.LogError($"Message send error {e.Message}");
                    Stop();
                }
            }

            _serialPort.Close();
            Stop();
            logger?.LogInformation("SerialCommunicator stopped");
        }
    }
}
