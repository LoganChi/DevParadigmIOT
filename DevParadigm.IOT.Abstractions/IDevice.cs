using System.Threading.Tasks;

namespace DevParadigm.IOT.Abstractions
{
    /// <summary>
    /// 工业设备抽象接口
    /// </summary>
    public interface IDevice
    {
        string DeviceId { get; }
        string DeviceName { get; }
        bool IsConnected { get; }

        /// <summary>
        /// 执行紧急停止
        /// </summary>
        Task EmergencyStopAsync();

        /// <summary>
        /// 检查设备安全状态
        /// </summary>
        Task<bool> CheckSafetyAsync();

        /// <summary>
        /// 读取数据点
        /// </summary>
        Task<T> ReadAsync<T>(string address);

        /// <summary>
        /// 写入数据点
        /// </summary>
        Task WriteAsync<T>(string address, T value);

        /// <summary>
        /// 发送交互确认请求
        /// </summary>
        Task SendInteractionRequestAsync(string message, string code);

        /// <summary>
        /// 获取数据点物理地址
        /// </summary>
        string GetTagAddress(string tagName);
    }
}
