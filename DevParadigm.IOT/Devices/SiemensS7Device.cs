using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Abstractions.Config;
using S7.Net;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Devices
{
    public class SiemensS7Device : IDevice
    {
        private readonly Plc _plc;
        private readonly IoTDeviceConfig _config;

        public string DeviceId => _config.DeviceId;
        public string DeviceName => _config.DeviceName;

        public bool IsConnected => _plc != null && _plc.IsConnected;

        public SiemensS7Device(IoTDeviceConfig config)
        {
            _config = config;

            var cpuType = Enum.Parse<CpuType>(config.Options.GetValueOrDefault("CpuType", "S71200"));
            var rack = short.Parse(config.Options.GetValueOrDefault("Rack", "0"));
            var slot = short.Parse(config.Options.GetValueOrDefault("Slot", "1"));

            _plc = new Plc(cpuType, config.IpAddress, rack, slot);
        }

        public string GetTagAddress(string tagName)
        {
            var tag = _config.Tags.FirstOrDefault(t => t.Name == tagName);
            return tag?.Address ?? tagName;
        }

        public async Task EmergencyStopAsync()
        {
            // 尝试查找名为 "EmergencyStop" 的 Tag，如果没找到则使用默认地址
            var address = GetTagAddress("EmergencyStop");
            if (address == "EmergencyStop") address = "M0.0"; // 默认 fallback

            if (!IsConnected) await ConnectAsync();
            await _plc.WriteAsync(address, true);
            Console.WriteLine($"[{DeviceName}] Emergency Stop Triggered!");
        }

        public async Task<bool> CheckSafetyAsync()
        {
            var address = GetTagAddress("SafetyStatus");
            if (address == "SafetyStatus") address = "M0.1"; // 默认 fallback

            if (!IsConnected) await ConnectAsync();
            try 
            {
                var result = await _plc.ReadAsync(address);
                return Convert.ToBoolean(result);
            }
            catch
            {
                return false;
            }
        }

        public async Task<T> ReadAsync<T>(string addressOrTag)
        {
            if (!IsConnected) await ConnectAsync();
            
            // 尝试解析为 Tag 地址
            var actualAddress = GetTagAddress(addressOrTag);
            
            // S7.Net 支持泛型读取
            var result = await _plc.ReadAsync(actualAddress);
            if (result == null) return default!;
            return (T)Convert.ChangeType(result, typeof(T));
        }

        public async Task WriteAsync<T>(string addressOrTag, T value)
        {
            if (!IsConnected) await ConnectAsync();
            if (value == null) throw new ArgumentNullException(nameof(value));
            var actualAddress = GetTagAddress(addressOrTag);
            await _plc.WriteAsync(actualAddress, value);
        }

        public async Task SendInteractionRequestAsync(string message, string code)
        {
            Console.WriteLine($"[{DeviceName}] HMI Interaction Request: {message} (Code: {code})");
            await Task.CompletedTask;
        }

        private async Task ConnectAsync()
        {
            try
            {
                await _plc.OpenAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to connect to PLC {DeviceName}: {ex.Message}");
                throw;
            }
        }
    }
}
