using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Abstractions.Config;
using DevParadigm.IOT.Devices;
using System;

namespace DevParadigm.IOT.Services
{
    public class DeviceFactory : IDeviceFactory
    {
        public IDevice CreateDevice(IoTDeviceConfig config)
        {
            return config.Type switch
            {
                DeviceType.SiemensS7 => new SiemensS7Device(config),
                DeviceType.ModbusTCP => new ModbusDevice(config),
                DeviceType.Simulation => new SimulationDevice(config),
                _ => throw new ArgumentException($"Unsupported device type: {config.Type}", nameof(config))
            };
        }
    }
}
