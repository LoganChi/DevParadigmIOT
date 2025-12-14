using DevParadigm.Basement.Units;
using DevParadigm.IOT.Abstractions;

namespace DevParadigm.IOT.Contexts
{
    /// <summary>
    /// IoT 业务上下文封装
    /// </summary>
    public class IoTContext
    {
        private readonly BusinessUnit _unit;

        public IoTContext(BusinessUnit unit)
        {
            _unit = unit;
            if (_unit.Extensions == null)
            {
                // 注意：BusinessUnit 是 record，如果 Extensions 为 null，这里无法赋值回去
                // 但通常我们在创建 BusinessUnit 时会初始化 Extensions
                throw new InvalidOperationException("BusinessUnit must have Extensions initialized for IoT context.");
            }
        }

        /// <summary>
        /// 当前操作的设备实例
        /// </summary>
        public IDevice? Device
        {
            get => _unit.Extensions!.TryGetValue("Device", out var obj) ? obj as IDevice : null;
            set 
            {
                if (value != null)
                    _unit.Extensions!["Device"] = value;
            }
        }

        /// <summary>
        /// 当前重试次数
        /// </summary>
        public int CurrentRetryCount
        {
            get => _unit.Extensions!.TryGetValue("RetryCount", out var obj) ? (int)obj : 0;
            set => _unit.Extensions!["RetryCount"] = value;
        }

        /// <summary>
        /// 原始业务单元
        /// </summary>
        public BusinessUnit Unit => _unit;
    }
}
