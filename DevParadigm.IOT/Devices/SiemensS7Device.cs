using DevParadigm.IOT.Abstractions;
using S7.Net;
using System;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Devices
{
    public class SiemensS7Device : IDevice
    {
        private readonly Plc _plc;
        public string DeviceId { get; }
        public string DeviceName { get; }

        public bool IsConnected => _plc != null && _plc.IsConnected;

        public SiemensS7Device(string deviceId, string deviceName, CpuType cpu, string ip, short rack, short slot)
        {
            DeviceId = deviceId;
            DeviceName = deviceName;
            _plc = new Plc(cpu, ip, rack, slot);
        }

        public async Task EmergencyStopAsync()
        {
            // 实际场景通常是写入某个特定的急停地址
            // 这里为了演示，假设写入 M0.0 为 true 触发急停
            if (!IsConnected) await ConnectAsync();
            await _plc.WriteAsync("M0.0", true);
            Console.WriteLine($"[{DeviceName}] Emergency Stop Triggered!");
        }

        public async Task<bool> CheckSafetyAsync()
        {
            if (!IsConnected) await ConnectAsync();
            // 假设读取 M0.1 作为安全状态信号
            // 实际可能需要读取多个传感器状态
            var isSafe = (bool)await _plc.ReadAsync("M0.1");
            return isSafe;
        }

        public async Task<T> ReadAsync<T>(string address)
        {
            if (!IsConnected) await ConnectAsync();
            // S7.Net 支持泛型读取
            var result = await _plc.ReadAsync(address);
            return (T)Convert.ChangeType(result, typeof(T));
        }

        public async Task WriteAsync<T>(string address, T value)
        {
            if (!IsConnected) await ConnectAsync();
            await _plc.WriteAsync(address, value);
        }

        public async Task SendInteractionRequestAsync(string message, string code)
        {
            // 模拟发送到 HMI，例如写入某个 DB 块的字符串区域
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
