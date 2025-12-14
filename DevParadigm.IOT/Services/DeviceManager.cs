using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Abstractions.Config;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Services
{
    public class DeviceManager : IDeviceManager
    {
        private readonly IDeviceFactory _deviceFactory;
        private readonly List<IoTDeviceConfig> _configs;
        private readonly ConcurrentDictionary<string, IDevice> _devices = new();
        private bool _isInitialized = false;

        // 这里我们假设 IoTDeviceConfig 是通过 DI 注入的 List 配置
        // 实际上可能是一个包含 List<IoTDeviceConfig> 的 Options 对象，为了简单起见，我们使用 OptionsWrapper<List<IoTDeviceConfig>>
        public DeviceManager(IDeviceFactory deviceFactory, IOptions<List<IoTDeviceConfig>> configs)
        {
            _deviceFactory = deviceFactory;
            _configs = configs.Value;
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized) return;

            foreach (var config in _configs)
            {
                // 如果配置了多个同名设备，后者会覆盖前者
                if (_devices.ContainsKey(config.DeviceId)) continue;

                var device = _deviceFactory.CreateDevice(config);
                _devices.TryAdd(config.DeviceId, device);
            }
            
            _isInitialized = true;
            await Task.CompletedTask;
        }

        public IDevice? GetDevice(string deviceId)
        {
            _devices.TryGetValue(deviceId, out var device);
            return device;
        }

        public IEnumerable<IDevice> GetAllDevices()
        {
            return _devices.Values;
        }
    }
}
