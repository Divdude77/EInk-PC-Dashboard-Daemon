using System.IO.Ports;

namespace EInkDashboard.SerialManager
{
    public class SerialCom
    {
        private readonly string _portName;
        private readonly int _baudRate;
        private readonly SerialPort _serialPort;

        public SerialCom(string portName, int baudRate = 9600, int timeOut = 2000)
        {
            _portName = portName;
            _baudRate = baudRate;
            _serialPort = new(_portName, _baudRate)
            {
                ReadTimeout = timeOut
            };
        }

        public async Task<bool> Open(int timeoutMs = 1000)
        {
            if (_serialPort.IsOpen)
                return true;


            Console.WriteLine($"Opening serial port: {_portName} at {_baudRate} baud.");
            Task openTask = Task.Run(_serialPort.Open);

            if (await Task.WhenAny(openTask, Task.Delay(timeoutMs)) != openTask)
            {
                Console.WriteLine($"Failed to open serial port: {_portName} within {timeoutMs} ms.");
                return false;
            }

            Thread.Sleep(2000); // Wait for the port to open
                
            return true;
        }

        public void SetTimeout(int timeOut)
        {
            _serialPort.ReadTimeout = timeOut;
        }

        public void Close()
        {
            if (_serialPort.IsOpen)
            {
                _serialPort.Close();
            }
        }

        public void Write(string data)
        {
            if (_serialPort.IsOpen)
            {
                Console.WriteLine($"SERIAL WRITE: {data}");
                Console.WriteLine();
                _serialPort.WriteLine(data);
            }
            else
            {
                throw new InvalidOperationException("Serial port is not open.");
            }
        }

        public string Read()
        {
            if (!_serialPort.IsOpen)
            {
                throw new InvalidOperationException("Serial port is not open.");
            }

            try
            {
                string line = _serialPort.ReadLine().Trim();
                Console.WriteLine($"SERIAL READ: {line}");
                Console.WriteLine();
                return line;
            }
            catch (TimeoutException)
            {
                return "";
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Serial I/O error: {ex.Message}");
                throw;
            }
        }
    }
}
