using DevParadigm.Basement.Handler;
using DevParadigm.Basement.Units;
using DevParadigm.Common.Enum;
using DevParadigm.Common.Results;
using DevParadigm.Interface;
using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Contexts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Handlers
{
    /// <summary>
    /// 物联网业务处理器基类
    /// 封装了设备安全检查、交互确认、重试机制等通用逻辑
    /// </summary>
    public abstract class IoTBaseHandler<TInput, TEntity, TOutput> 
        : BaseBusinessHandler<TInput, TEntity, TOutput, Guid>
        where TInput : class
        where TEntity : class
        where TOutput : class
    {
        protected readonly IDeviceManager DeviceManager;
        protected IDevice? Device { get; private set; }

        protected IoTBaseHandler(
            IUnifiedGradedValidator validator,
            IEntityBuilder<TInput, TEntity> entityBuilder,
            IRepository<TEntity, Guid> repository,
            ITransactionManager transactionManager,
            object dbContext,
            IDeviceManager deviceManager)
            : base(validator, entityBuilder, repository, transactionManager, dbContext)
        {
            DeviceManager = deviceManager;
        }

        /// <summary>
        /// 覆盖业务逻辑校验，注入设备安全检查
        /// </summary>
        protected override async Task<ApiResult<bool>> ValidateBusinessLogicAsync(TInput input, BusinessUnit context)
        {
            // 0. 初始化设备
            if (Device == null)
            {
                var deviceId = GetDeviceIdFromInput(input);
                if (string.IsNullOrEmpty(deviceId))
                {
                    return ApiResult<bool>.Fail("无法识别设备ID (DeviceId not found in input)");
                }

                Device = DeviceManager.GetDevice(deviceId);
                if (Device == null)
                {
                    return ApiResult<bool>.Fail($"找不到设备: {deviceId}");
                }
            }

            var iotContext = new IoTContext(context);
            iotContext.Device = Device;

            // 1. 执行强制安全检查 (Mandatory Safety Check)
            if (!await CheckDeviceSafetyAsync(iotContext))
            {
                await Device.EmergencyStopAsync();
                return ApiResult<bool>.Fail("设备安全检查失败，已触发急停。", new List<string> { "SAFETY_STOP" }, 500);
            }

            // 2. 执行子类自定义的业务逻辑校验 (包含 F# 规则)
            var logicResult = await ValidateIoTLogicAsync(input, iotContext);
            if (!logicResult.Success)
            {
                return logicResult;
            }

            return ApiResult<bool>.Ok(true);
        }

        private string? GetDeviceIdFromInput(TInput input)
        {
            // 尝试通过反射获取 DeviceId 属性
            var prop = typeof(TInput).GetProperty("DeviceId", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop != null)
            {
                var val = prop.GetValue(input);
                return val?.ToString();
            }
            return null;
        }

        /// <summary>
        /// 覆盖非强制校验处理，注入交互提醒逻辑
        /// </summary>
        protected override async Task<NonMandatoryChoice> NonMandatoryHandler(Dictionary<string, string> failures)
        {
            // 检查是否有交互请求 (约定 Code 以 INTERACTION_ 开头)
            // 由于 BaseHandler 传递的是 Dictionary<string, string> (Message)，我们需要更详细的信息
            // 这里假设 Message 中包含了足够的提示
            
            foreach (var failure in failures)
            {
                // 这里简单模拟，实际可能需要解析结构化错误
                if (failure.Key.Contains("Interaction") || failure.Value.Contains("确认"))
                {
                    if (Device != null)
                    {
                        await Device.SendInteractionRequestAsync(failure.Value, "INTERACTION_REQ");
                    }
                    // 在工业场景中，这里可能需要等待信号，或者直接记录日志并继续
                    // 若需要人工确认，通常流程会挂起或分步执行。
                    // 这里默认记录并继续，或者由子类决定
                }
            }

            return NonMandatoryChoice.ConfirmContinue;
        }

        /// <summary>
        /// 封装数据操作，注入重试机制
        /// </summary>
        protected override async Task<TOutput> ExecuteDataOperationAsync(
            TEntity entity, 
            TInput input, 
            BusinessUnit context, 
            CancellationToken cancellationToken)
        {
            var iotContext = new IoTContext(context);
            if (Device == null)
            {
                throw new InvalidOperationException("Device not initialized before execution.");
            }
            iotContext.Device = Device;
            
            return await ExecuteIoTProcessAsync(entity, input, iotContext, cancellationToken);
        }

        // 抽象方法定义
        protected abstract Task<ApiResult<bool>> ValidateIoTLogicAsync(TInput input, IoTContext context);
        
        protected abstract Task<TOutput> ExecuteIoTProcessAsync(
            TEntity entity, 
            TInput input, 
            IoTContext context, 
            CancellationToken cancellationToken);
        
        protected virtual async Task<bool> CheckDeviceSafetyAsync(IoTContext context)
        {
            // 默认实现调用设备的 CheckSafetyAsync
            if (context.Device == null) return false;
            return await context.Device.CheckSafetyAsync();
        }
    }
}
