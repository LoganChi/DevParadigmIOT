namespace DevParadigm.IOT.Flows

open System
open System.Threading.Tasks
open DevParadigm.IOT.Abstractions

/// 定义工序流的核心类型：接收设备上下文，返回异步结果
type Flow<'T> = IDevice -> Task<Result<'T, string>>

module IoTFlow =
    
    // --- 基础算子 (Basic Combinators) ---

    /// 将值包装为 Flow
    let returnV (x: 'T) : Flow<'T> = 
        fun _ -> Task.FromResult(Ok x)

    /// 失败流
    let fail (msg: string) : Flow<'T> = 
        fun _ -> Task.FromResult(Error msg)

    /// Bind: 串联两个流，前一个成功才执行后一个
    let bind (f: 'T -> Flow<'U>) (step: Flow<'T>) : Flow<'U> =
        fun device -> task {
            try
                let! result = step device
                match result with
                | Ok value -> return! f value device
                | Error err -> return Error err
            with ex ->
                return Error ex.Message
        }

    /// Map: 转换流的结果
    let map (f: 'T -> 'U) (step: Flow<'T>) : Flow<'U> =
        bind (fun x -> returnV (f x)) step

    /// Tee: 执行副作用（如日志）而不改变流的结果
    let tee (action: 'T -> unit) (step: Flow<'T>) : Flow<'T> =
        bind (fun x -> 
            try 
                action x 
            with _ -> () // 忽略副作用的异常
            returnV x
        ) step

    // --- 计算表达式 (Computation Expression) ---
    // 允许使用 flow { let! x = ... } 语法
    
    type FlowBuilder() =
        member _.Bind(m, f) = bind f m
        member _.Return(x) = returnV x
        member _.ReturnFrom(m) = m
        member _.Zero() = returnV ()
        member _.Combine(a, b) = bind (fun _ -> b) a
        member _.Delay(f) = f()

    let flow = FlowBuilder()

    // --- IoT 专用算子 (IoT Operators) ---

    /// 读取 PLC 地址
    let read<'T> (address: string) : Flow<'T> =
        fun device -> task {
            try
                let! value = device.ReadAsync<'T>(address)
                return Ok value
            with ex ->
                return Error (sprintf "Read Error [%s]: %s" address ex.Message)
        }

    /// 写入 PLC 地址
    let write<'T> (address: string) (value: 'T) : Flow<unit> =
        fun device -> task {
            try
                do! device.WriteAsync(address, value)
                return Ok ()
            with ex ->
                return Error (sprintf "Write Error [%s]: %s" address ex.Message)
        }

    /// 检查安全状态
    let checkSafety : Flow<unit> =
        fun device -> task {
            try
                let! isSafe = device.CheckSafetyAsync()
                if isSafe then return Ok ()
                else return Error "Device Safety Check Failed"
            with ex ->
                return Error (sprintf "Safety Check Error: %s" ex.Message)
        }

    /// 延时
    let delay (ms: int) : Flow<unit> =
        fun _ -> task {
            do! Task.Delay(ms)
            return Ok ()
        }

    // --- 高级控制流 (Advanced Control Flow) ---

    /// 重试逻辑
    let rec retry (times: int) (intervalMs: int) (step: Flow<'T>) : Flow<'T> =
        fun device -> task {
            let! result = step device
            match result with
            | Ok v -> return Ok v
            | Error err ->
                if times > 0 then
                    do! Task.Delay(intervalMs)
                    return! retry (times - 1) intervalMs step device
                else
                    return Error (sprintf "Retried out. Last error: %s" err)
        }

    /// 条件检查 (Assertion)
    let assertCondition (predicate: 'T -> bool) (errorMsg: string) (step: Flow<'T>) : Flow<'T> =
        bind (fun x -> 
            if predicate x then returnV x 
            else fail errorMsg
        ) step

    /// 轮询直到满足条件
    let rec pollUntil (condition: 'T -> bool) (intervalMs: int) (maxAttempts: int) (step: Flow<'T>) : Flow<'T> =
        fun device -> task {
            let! result = step device
            match result with
            | Ok v -> 
                if condition v then return Ok v
                else
                    if maxAttempts > 0 then
                        do! Task.Delay(intervalMs)
                        return! pollUntil condition intervalMs (maxAttempts - 1) step device
                    else
                        return Error "Polling timeout: Condition not met"
            | Error e -> return Error e
        }

    // --- C# Interop ---
    
    /// 供 C# 调用的运行器
    type Runner =
        static member RunAsync(device: IDevice, flowStep: Flow<'T>) =
            task {
                let! result = flowStep device
                match result with
                | Ok v -> return (true, v, null)
                | Error e -> return (false, Unchecked.defaultof<'T>, e)
            }
        
        // 显式工厂方法，确保 C# 可以获取 Flow 对象
        static member CreateRead<'T>(address: string) = read<'T> address
        static member CreateWrite<'T>(address: string, value: 'T) = write<'T> address value
