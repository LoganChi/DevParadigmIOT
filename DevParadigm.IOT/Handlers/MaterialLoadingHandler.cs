using DevParadigm.Basement.Handler;
using DevParadigm.Basement.Units;
using DevParadigm.Common.Results;
using DevParadigm.Interface;
using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Contexts;
using DevParadigm.IOT.Models;
using DevParadigm.IOT.Flows;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DevParadigm.IOT.Handlers
{
    public class MaterialLoadingHandler : IoTBaseHandler<LoadingInput, LoadingTask, LoadingResult>
    {
        public MaterialLoadingHandler(
            IUnifiedGradedValidator validator,
            IEntityBuilder<LoadingInput, LoadingTask> entityBuilder,
            IRepository<LoadingTask, Guid> repository,
            ITransactionManager transactionManager,
            object dbContext,
            IDevice device)
            : base(validator, entityBuilder, repository, transactionManager, dbContext, device)
        {
        }

        protected override async Task<ApiResult<bool>> ValidateIoTLogicAsync(LoadingInput input, IoTContext context)
        {
            // 使用 F# 逻辑进行快速预检 (例如只检查 Ready 信号)
            // 这里演示如何调用 F# 的通用读+检查
            
            // 注意：这里为了演示，硬编码了地址
            var checkFlow = IoTFlow.Runner.CreateRead<bool>("ReadyStatus");
            var (success, isReady, error) = await IoTFlow.Runner.RunAsync(Device, checkFlow);

            if (!success)
            {
                // 读取失败，可能是通讯故障
                return ApiResult<bool>.Fail($"预检通讯失败: {error}");
            }

            if (!isReady)
            {
                // 设备逻辑状态未就绪
                return ApiResult<bool>.Fail("设备未就绪 (ReadyStatus=false)");
            }

            return ApiResult<bool>.Ok(true);
        }

        protected override async Task<LoadingResult> ExecuteIoTProcessAsync(
            LoadingTask entity, 
            LoadingInput input, 
            IoTContext context, 
            CancellationToken cancellationToken)
        {
            // 调用 F# 定义的完整工序流 (包含了重试、轮询、安全检查等复杂逻辑)
            var processFlow = MaterialFlows.loadingProcess(
                readyAddr: "ReadyStatus",
                motorAddr: "MotorStart",
                sensorAddr: "SensorArrived"
            );

            var (success, resultMsg, errorMsg) = await IoTFlow.Runner.RunAsync(Device, processFlow);

            if (!success)
            {
                // 工序执行失败 (超时、错误等)
                throw new Exception($"工序执行失败: {errorMsg}");
            }

            return new LoadingResult
            {
                Success = true,
                Message = $"{resultMsg} (Material: {input.MaterialId})",
                CompletedAt = DateTime.Now
            };
        }
    }
}
