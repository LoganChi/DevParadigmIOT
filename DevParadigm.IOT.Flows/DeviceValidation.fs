namespace DevParadigm.IOT.Flows

open System.Threading.Tasks
open DevParadigm.IOT.Abstractions
open DevParadigm.Common.Results
open BusinessValidation.Basement

/// IoT 验证器：复用 Validator，上下文为 IDevice
type DeviceValidator<'T> = Validator<'T, IDevice>

module DeviceValidation =
    
    // 复用 BusinessValidation.Basement.ValidatorCombinators 中的组合逻辑
    // 不需要重新实现 all, failFast 等

    /// 验证读取值 (核心 IoT 验证算子)
    let verifyRead<'T, 'Val> (address: string) (predicate: 'Val -> bool) (errorMsg: string) : DeviceValidator<'T> =
        fun target device -> task {
            try
                let! value = device.ReadAsync<'Val>(address)
                if predicate value then 
                    return FsValidationResult<'T>.Success target
                else 
                    // 验证失败，构造错误
                    let error = BusinessError("IOT_READ_INVALID", errorMsg, address)
                    return FsValidationResult<'T>.Failure target [error]
            with ex ->
                let error = BusinessError("IOT_READ_ERROR", sprintf "Read Failed: %s" ex.Message, address)
                return FsValidationResult<'T>.Failure target [error]
        }

    /// 针对设备连接状态的校验
    let ensureConnected : DeviceValidator<'T> =
        fun target device -> task {
            if device.IsConnected then 
                return FsValidationResult<'T>.Success target
            else 
                let error = BusinessError("IOT_DISCONNECTED", "Device is not connected")
                return FsValidationResult<'T>.Failure target [error]
        }

    /// 安全检查校验
    let ensureSafe : DeviceValidator<'T> =
        fun target device -> task {
            try
                let! isSafe = device.CheckSafetyAsync()
                if isSafe then 
                    return FsValidationResult<'T>.Success target
                else 
                    let error = BusinessError("IOT_SAFETY_VIOLATION", "Device Safety Check Failed")
                    return FsValidationResult<'T>.Failure target [error]
            with ex ->
                let error = BusinessError("IOT_SAFETY_ERROR", sprintf "Safety Check Error: %s" ex.Message)
                return FsValidationResult<'T>.Failure target [error]
        }

    // 暴露计算表达式，直接使用 ValidatorCombinators.asyncValidation
    let deviceCheck = ValidatorCombinators.asyncValidation
