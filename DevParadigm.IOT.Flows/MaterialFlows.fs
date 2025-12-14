namespace DevParadigm.IOT.Flows

open DevParadigm.IOT.Abstractions
open IoTFlow

module MaterialFlows =

    /// 定义具体的上料流程
    /// 使用 flow 计算表达式组合各个原子操作
    let loadingProcess (readyAddr: string) (motorAddr: string) (sensorAddr: string) : Flow<string> =
        flow {
            // 1. 强制安全检查
            do! checkSafety

            // 2. 检查设备就绪 (带重试: 3次, 间隔500ms)
            let! isReady = 
                read<bool> readyAddr
                |> retry 3 500
            
            if not isReady then
                return! fail "Device is not ready after retries"
            
            // 3. 启动电机
            do! write<bool> motorAddr true

            // 4. 等待物料到位 (轮询: 最多20次, 间隔500ms -> 10秒超时)
            let! arrived = 
                read<bool> sensorAddr
                |> pollUntil (fun x -> x) 500 20
            
            // 5. 无论结果如何，尝试停止电机 (这里简化处理，实际可能需要 use/try-finally 语义)
            // 为了安全，我们再次写入停止，忽略可能的写入错误(或者处理它)
            do! write<bool> motorAddr false
                |> tee (fun _ -> ()) // 忽略停止的返回值

            if arrived then
                return "Material Loaded Successfully"
            else
                return! fail "Material Loading Timeout"
        }
