using System.Collections.Generic;

namespace DevParadigm.IOT.Abstractions.Config
{
    public class IoTDeviceConfig
    {
        public string DeviceId { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public DeviceType Type { get; set; }
        public string IpAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        
        /// <summary>
        /// 额外配置选项 (如 Slot, Rack, SlaveId 等)
        /// </summary>
        public Dictionary<string, string> Options { get; set; } = new();
        
        /// <summary>
        /// 数据点定义
        /// </summary>
        public List<IoTTagConfig> Tags { get; set; } = new();
    }

    public enum DeviceType
    {
        Unknown = 0,
        SiemensS7 = 1,
        ModbusTCP = 2,
        Simulation = 3
    }

    public class IoTTagConfig
    {
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string DataType { get; set; } = "String"; // Bool, Int16, Float, etc.
        public string? InitialValue { get; set; } // For Simulation
    }
}
