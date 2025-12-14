using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Abstractions.Config;
using NModbus;
using System;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Devices
{
    public class ModbusDevice : IDevice
    {
        private readonly TcpClient _tcpClient;
        private readonly IModbusMaster _master;
        private readonly IoTDeviceConfig _config;
        private readonly byte _slaveId;

        public string DeviceId => _config.DeviceId;
        public string DeviceName => _config.DeviceName;

        public bool IsConnected => _tcpClient != null && _tcpClient.Connected;

        public ModbusDevice(IoTDeviceConfig config)
        {
            _config = config;
            
            _slaveId = byte.Parse(config.Options.GetValueOrDefault("SlaveId", "1"));
            
            _tcpClient = new TcpClient();
            var factory = new ModbusFactory();
            _master = factory.CreateMaster(_tcpClient);
        }

        public string GetTagAddress(string tagName)
        {
            var tag = _config.Tags.FirstOrDefault(t => t.Name == tagName);
            return tag?.Address ?? tagName;
        }

        private async Task EnsureConnectionAsync()
        {
            if (!_tcpClient.Connected)
            {
                await _tcpClient.ConnectAsync(_config.IpAddress, _config.Port);
            }
        }

        public async Task EmergencyStopAsync()
        {
            await EnsureConnectionAsync();
            var addressStr = GetTagAddress("EmergencyStop");
            if (addressStr == "EmergencyStop") addressStr = "0"; // Default Coil 0

            ushort address = ushort.Parse(addressStr);
            await _master.WriteSingleCoilAsync(_slaveId, address, true);
            Console.WriteLine($"[{DeviceName}] Emergency Stop Triggered via Modbus Coil {address}!");
        }

        public async Task<bool> CheckSafetyAsync()
        {
            await EnsureConnectionAsync();
            var addressStr = GetTagAddress("SafetyStatus");
            if (addressStr == "SafetyStatus") addressStr = "1"; // Default Coil 1

            ushort address = ushort.Parse(addressStr);
            var result = await _master.ReadCoilsAsync(_slaveId, address, 1);
            return result[0];
        }

        public async Task<T> ReadAsync<T>(string addressOrTag)
        {
            await EnsureConnectionAsync();
            
            var addressStr = GetTagAddress(addressOrTag);
            ushort startAddress = ushort.Parse(addressStr);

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

        public async Task WriteAsync<T>(string addressOrTag, T value)
        {
            await EnsureConnectionAsync();
            
            var addressStr = GetTagAddress(addressOrTag);
            ushort startAddress = ushort.Parse(addressStr);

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
            Console.WriteLine($"[{DeviceName}] HMI Interaction Request: {message} (Code: {code})");
            await Task.CompletedTask;
        }
    }
}
