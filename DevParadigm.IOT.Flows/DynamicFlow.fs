namespace DevParadigm.IOT.Flows

open DevParadigm.IOT.Abstractions
open IoTFlow
open System
open System.Threading.Tasks

// 动态流程配置模型 (Dynamic Flow Configuration Model)
// 这种结构非常适合序列化为 JSON/YAML，由 AI 生成或配置中心下发
type StepAction =
    | ReadCheck of tag: string * expect: string // 读取并校验 (简化为字符串对比)
    | Write of tag: string * value: string      // 写入 (运行时尝试解析类型)
    | Delay of ms: int

type FlowStep = {
    Name: string
    Action: StepAction
    RetryCount: int
    RetryInterval: int
    Timeout: int // For polling
}

module DynamicFlow = 

    /// 尝试将字符串解析为 PLC 支持的基本类型
    let private parseValue (v: string) =
        match System.Boolean.TryParse v with
        | true, b -> box b
        | _ -> 
            match System.Int32.TryParse v with
            | true, i -> box i
            | _ -> 
                match System.Double.TryParse v with
                | true, d -> box d
                | _ -> box v

    /// 将配置步骤转换为 Flow 算子
    let private convertStep (step: FlowStep) : Flow<unit> =
        let actionFlow = 
            match step.Action with
            | Delay ms -> 
                IoTFlow.delay ms
            
            | Write (tag, valStr) ->
                fun (device: IDevice) -> task {
                    let value = parseValue valStr
                    try
                        // 利用 IDevice 的泛型方法，但传入 obj
                        // 注意：底层实现需支持 obj (SiemensS7Device 和 SimulationDevice 都支持)
                        do! device.WriteAsync<obj>(tag, value)
                        return Ok ()
                    with ex -> 
                        return Error (sprintf "Write Error [%s]: %s" step.Name ex.Message)
                }

            | ReadCheck (tag, expectStr) ->
                fun (device: IDevice) -> task {
                    try
                        let! valObj = device.ReadAsync<obj>(tag)
                        let valStr = if isNull valObj then "null" else valObj.ToString()
                        
                        // 忽略大小写比较
                        if valStr.Equals(expectStr, StringComparison.OrdinalIgnoreCase) then
                            return Ok ()
                        else
                            return Error (sprintf "Check Failed [%s]: Expected '%s', Got '%s'" step.Name expectStr valStr)
                    with ex ->
                        return Error (sprintf "Read Error [%s]: %s" step.Name ex.Message)
                }

        // 应用高级控制逻辑 (Retry/Poll)
        if step.RetryCount > 0 then
            // 简单的重试逻辑封装
            let rec retryLoop count =
                fun device -> task {
                    let! result = actionFlow device
                    match result with
                    | Ok _ -> return Ok ()
                    | Error _ when count > 0 ->
                        do! Task.Delay(step.RetryInterval)
                        return! retryLoop (count - 1) device
                    | Error err -> return Error err
                }
            retryLoop step.RetryCount
        else
            actionFlow

    /// 构建动态流程
    let build (steps: FlowStep list) : Flow<unit> =
        steps 
        |> List.map convertStep
        |> List.fold (fun acc next -> IoTFlow.bind (fun _ -> next) acc) (IoTFlow.returnV ())
