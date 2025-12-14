using System.Collections.Generic;
using System.Threading.Tasks;
using DevParadigm.IOT.Abstractions.Config;

namespace DevParadigm.IOT.Abstractions
{
    public interface IDeviceManager
    {
        /// <summary>
        /// 初始化所有设备连接
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// 获取指定设备
        /// </summary>
        IDevice? GetDevice(string deviceId);

        /// <summary>
        /// 获取所有设备
        /// </summary>
        IEnumerable<IDevice> GetAllDevices();
    }

    public interface IDeviceFactory
    {
        /// <summary>
        /// 根据配置创建设备实例
        /// </summary>
        IDevice CreateDevice(IoTDeviceConfig config);
    }
}
