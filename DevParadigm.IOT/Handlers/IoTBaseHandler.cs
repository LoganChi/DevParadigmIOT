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
        protected readonly IDevice Device;

        protected IoTBaseHandler(
            IUnifiedGradedValidator validator,
            IEntityBuilder<TInput, TEntity> entityBuilder,
            IRepository<TEntity, Guid> repository,
            ITransactionManager transactionManager,
            object dbContext,
            IDevice device)
            : base(validator, entityBuilder, repository, transactionManager, dbContext)
        {
            Device = device;
        }

        /// <summary>
        /// 覆盖业务逻辑校验，注入设备安全检查
        /// </summary>
        protected override async Task<ApiResult<bool>> ValidateBusinessLogicAsync(TInput input, BusinessUnit context)
        {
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
                    await Device.SendInteractionRequestAsync(failure.Value, "INTERACTION_REQ");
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
            
            // 获取重试策略配置 (可从 Input 或 Config 获取)
            int maxRetries = 3;
            int currentRetry = 0;
            TimeSpan delay = TimeSpan.FromSeconds(1);

            while (true)
            {
                try
                {
                    iotContext.CurrentRetryCount = currentRetry;
                    return await ExecuteIoTProcessAsync(entity, input, iotContext, cancellationToken);
                }
                catch (Exception ex)
                {
                    currentRetry++;
                    if (currentRetry > maxRetries)
                    {
                        // 抛出异常前可以记录重试失败日志
                        throw new Exception($"操作重试 {maxRetries} 次后失败: {ex.Message}", ex);
                    }

                    // 这里可以记录重试日志
                    // Logger.LogWarning(...) 
                    
                    await Task.Delay(delay, cancellationToken);
                }
            }
        }

        /// <summary>
        /// [抽象] IoT 特定业务逻辑校验 (通常调用 F# 库)
        /// </summary>
        protected abstract Task<ApiResult<bool>> ValidateIoTLogicAsync(TInput input, IoTContext context);

        /// <summary>
        /// [抽象] IoT 核心处理流程 (替代 ExecuteDataOperationAsync)
        /// </summary>
        protected abstract Task<TOutput> ExecuteIoTProcessAsync(
            TEntity entity, 
            TInput input, 
            IoTContext context, 
            CancellationToken cancellationToken);

        /// <summary>
        /// [虚方法] 默认设备安全检查
        /// </summary>
        protected virtual async Task<bool> CheckDeviceSafetyAsync(IoTContext context)
        {
            return await Device.CheckSafetyAsync();
        }
    }
}
