using DevParadigm.IOT.Abstractions;
using NModbus;
using System;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Devices
{
    public class ModbusDevice : IDevice
    {
        private readonly TcpClient _tcpClient;
        private readonly IModbusMaster _master;
        private readonly string _ip;
        private readonly int _port;
        private readonly byte _slaveId;

        public string DeviceId { get; }
        public string DeviceName { get; }

        public bool IsConnected => _tcpClient != null && _tcpClient.Connected;

        public ModbusDevice(string deviceId, string deviceName, string ip, int port = 502, byte slaveId = 1)
        {
            DeviceId = deviceId;
            DeviceName = deviceName;
            _ip = ip;
            _port = port;
            _slaveId = slaveId;
            
            _tcpClient = new TcpClient();
            var factory = new ModbusFactory();
            _master = factory.CreateMaster(_tcpClient);
        }

        private async Task EnsureConnectionAsync()
        {
            if (!_tcpClient.Connected)
            {
                await _tcpClient.ConnectAsync(_ip, _port);
            }
        }

        public async Task EmergencyStopAsync()
        {
            await EnsureConnectionAsync();
            // Write to a specific Coil for E-Stop (e.g., Coil 0)
            await _master.WriteSingleCoilAsync(_slaveId, 0, true);
            Console.WriteLine($"[{DeviceName}] Emergency Stop Triggered via Modbus Coil 0!");
        }

        public async Task<bool> CheckSafetyAsync()
        {
            await EnsureConnectionAsync();
            // Read Coil 1 for safety status
            var result = await _master.ReadCoilsAsync(_slaveId, 1, 1);
            return result[0];
        }

        public async Task<T> ReadAsync<T>(string address)
        {
            await EnsureConnectionAsync();
            ushort startAddress = ushort.Parse(address);

            if (typeof(T) == typeof(bool))
            {
                var bools = await _master.ReadCoilsAsync(_slaveId, startAddress, 1);
                return (T)(object)bools[0];
            }
            else if (typeof(T) == typeof(ushort))
            {
                var regs = await _master.ReadHoldingRegistersAsync(_slaveId, startAddress, 1);
                return (T)(object)regs[0];
            }
            else if (typeof(T) == typeof(short))
            {
                var regs = await _master.ReadHoldingRegistersAsync(_slaveId, startAddress, 1);
                return (T)(object)(short)regs[0];
            }
            // Add more types as needed (int, float, etc. require reading 2 registers and converting)
            
            throw new NotSupportedException($"Type {typeof(T).Name} not supported for simple Modbus read yet.");
        }

        public async Task WriteAsync<T>(string address, T value)
        {
            await EnsureConnectionAsync();
            ushort startAddress = ushort.Parse(address);

            if (value is bool bVal)
            {
                await _master.WriteSingleCoilAsync(_slaveId, startAddress, bVal);
            }
            else if (value is ushort uVal)
            {
                await _master.WriteSingleRegisterAsync(_slaveId, startAddress, uVal);
            }
            else
            {
                throw new NotSupportedException($"Type {typeof(T).Name} not supported for simple Modbus write yet.");
            }
        }

        public async Task SendInteractionRequestAsync(string message, string code)
        {
             // Modbus usually doesn't handle strings well without mapping registers.
             // We'll just log it here.
             Console.WriteLine($"[{DeviceName}] Interaction: {message}");
             await Task.CompletedTask;
        }
    }
}
