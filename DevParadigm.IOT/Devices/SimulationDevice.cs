using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Abstractions.Config;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Devices
{
    public class SimulationDevice : IDevice
    {
        private readonly IoTDeviceConfig _config;
        private readonly ConcurrentDictionary<string, object> _memory = new();

        public string DeviceId => _config.DeviceId;
        public string DeviceName => _config.DeviceName;
        public bool IsConnected => true; // Simulation is always connected

        public SimulationDevice(IoTDeviceConfig config)
        {
            _config = config;
            InitializeMemory();
        }

        private void InitializeMemory()
        {
            foreach (var tag in _config.Tags)
            {
                if (!string.IsNullOrEmpty(tag.InitialValue))
                {
                    var value = ParseValue(tag.InitialValue, tag.DataType);
                    _memory[tag.Name] = value;
                    // Also map address to value if needed, but GetTagAddress handles mapping
                    // We store by TagName in simulation for simplicity, 
                    // or we should follow the interface which takes "addressOrTag".
                    // Let's store by BOTH Address and Name to be safe, or resolve in Read/Write.
                    if (!string.IsNullOrEmpty(tag.Address))
                    {
                         _memory[tag.Address] = value;
                    }
                }
            }
        }

        private object ParseValue(string value, string dataType)
        {
            return dataType.ToLower() switch
            {
                "bool" => bool.Parse(value),
                "int" or "int16" or "int32" => int.Parse(value),
                "float" or "single" => float.Parse(value),
                "double" => double.Parse(value),
                _ => value
            };
        }

        public string GetTagAddress(string tagName)
        {
            var tag = _config.Tags.FirstOrDefault(t => t.Name == tagName);
            return tag?.Address ?? tagName;
        }

        public Task EmergencyStopAsync()
        {
            Console.WriteLine($"[SIMULATION] {DeviceName}: Emergency Stop Triggered!");
            return Task.CompletedTask;
        }

        public Task<bool> CheckSafetyAsync()
        {
            // Default to true if not set
            if (_memory.TryGetValue("SafetyStatus", out var val)) return Task.FromResult((bool)val);
            // Check by address
            var addr = GetTagAddress("SafetyStatus");
            if (_memory.TryGetValue(addr, out var valAddr)) return Task.FromResult((bool)valAddr);
            
            return Task.FromResult(true); 
        }

        public Task<T> ReadAsync<T>(string addressOrTag)
        {
            // Try as tag name
            if (_memory.TryGetValue(addressOrTag, out var val))
            {
                return Task.FromResult((T)Convert.ChangeType(val, typeof(T)));
            }

            // Try as address
            var tag = _config.Tags.FirstOrDefault(t => t.Name == addressOrTag);
            var address = tag?.Address ?? addressOrTag;

            if (_memory.TryGetValue(address, out var valAddr))
            {
                return Task.FromResult((T)Convert.ChangeType(valAddr, typeof(T)));
            }

            Console.WriteLine($"[SIMULATION] Read {addressOrTag} (Addr: {address}) -> Default");
            return Task.FromResult(default(T)!);
        }

        public Task WriteAsync<T>(string addressOrTag, T value)
        {
             // Update memory for both TagName and Address
            _memory[addressOrTag] = value!;
            
            var tag = _config.Tags.FirstOrDefault(t => t.Name == addressOrTag);
            if (tag != null)
            {
                _memory[tag.Name] = value!;
                if (!string.IsNullOrEmpty(tag.Address))
                {
                    _memory[tag.Address] = value!;
                }
            }
            else
            {
                // Maybe addressOrTag IS the address, find tag by address?
                var tagByAddr = _config.Tags.FirstOrDefault(t => t.Address == addressOrTag);
                if (tagByAddr != null)
                {
                    _memory[tagByAddr.Name] = value!;
                }
            }

            Console.WriteLine($"[SIMULATION] Write {addressOrTag} -> {value}");
            return Task.CompletedTask;
        }

        public Task SendInteractionRequestAsync(string message, string code)
        {
            Console.WriteLine($"[SIMULATION] {DeviceName}: Interaction Request - {message} ({code})");
            return Task.CompletedTask;
        }
    }
}