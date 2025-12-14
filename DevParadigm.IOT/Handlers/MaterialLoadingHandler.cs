using DevParadigm.Basement.Handler;
using DevParadigm.Basement.Units;
using DevParadigm.Common.Results;
using DevParadigm.Interface;
using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Contexts;
using DevParadigm.IOT.Models;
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
            // 业务校验逻辑：检查设备是否就绪
            // 假设读取地址 "DB1.DBX0.0" (Siemens) 或 "100" (Modbus) 表示 Ready
            // 这里为了通用，使用假设的地址 "ReadyStatus"
            // 注意：实际地址需根据设备类型配置
            
            try 
            {
                // 模拟检查
                // var isReady = await Device.ReadAsync<bool>("ReadyStatus");
                // if (!isReady) return ApiResult<bool>.Fail("设备未就绪");
                
                await Task.Delay(10); // 模拟IO耗时
                return ApiResult<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                return ApiResult<bool>.Fail($"设备状态检查异常: {ex.Message}");
            }
        }

        protected override async Task<LoadingResult> ExecuteIoTProcessAsync(
            LoadingTask entity, 
            LoadingInput input, 
            IoTContext context, 
            CancellationToken cancellationToken)
        {
            // 1. 启动上料电机
            await Device.WriteAsync("MotorStart", true);
            
            // 2. 等待物料到位 (模拟轮询)
            bool materialArrived = false;
            for (int i = 0; i < 10; i++)
            {
                // 假设 "SensorArrived" 是到位传感器地址
                // materialArrived = await Device.ReadAsync<bool>("SensorArrived");
                
                // 模拟
                await Task.Delay(500, cancellationToken);
                if (i > 5) materialArrived = true; // 模拟第6次到位

                if (materialArrived) break;
            }

            // 3. 停止电机
            await Device.WriteAsync("MotorStart", false);

            if (!materialArrived)
            {
                throw new Exception("上料超时，物料未到位");
            }

            return new LoadingResult
            {
                Success = true,
                Message = $"物料 {input.MaterialId} 上料成功",
                CompletedAt = DateTime.Now
            };
        }
    }
}
