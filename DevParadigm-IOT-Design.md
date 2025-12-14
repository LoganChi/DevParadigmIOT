# DevParadigm.IOT 架构设计文档

## 1. 概述

DevParadigm.IOT 是专为工业制造业场景设计的底层通用框架，基于 DevParadigm 核心架构扩展。它旨在解决工业数据采集、逻辑控制、设备安全、交互提醒及日志记录等核心问题。

框架采用 **C# (架构骨架)** + **F# (核心逻辑流控)** 的混合编程模式，确保类型安全的同时提供强大的函数式逻辑表达能力。

## 2. 核心架构

### 2.1 层次结构

```
DevParadigm.IOT (Class Library)
├── Abstractions        // 核心接口 (IDevice, IIoTContext)
├── Entities            // 领域实体 (DataPoint, DeviceState)
├── Handlers            // 业务处理器基类 (IoTBaseHandler)
└── Attributes          // 工业专用特性 (SafetyCheck, Interaction)

BusinessValidation (F# Project - Extension)
└── IoT                 // 函数式流控逻辑
    ├── Safety.fs       // 安全规则组合子
    ├── FlowControl.fs  // 流程控制 (Retry, Redo, Skip)
    └── Policies.fs     // 综合策略
```

### 2.2 核心概念

1.  **Safety First (安全优先)**: 所有操作前必须通过 Safety Validator。失败则立即触发急停 (Emergency Stop)。
2.  **Flow Control (流控)**: 使用函数式 Monad/Combinator 思想管理 "是否下一步"、"重试"、"允许重做"。
3.  **Interaction (交互)**: 通过非强制校验 (Non-mandatory) 返回交互指令（如：请确认模具已复位）。
4.  **Traceability (可追溯)**: 全链路日志记录。

## 3. 详细设计

### 3.1 上下文抽象 (IoTContext)

扩展 `BusinessUnit`，增加设备上下文。

```csharp
public class IoTContext
{
    private readonly BusinessUnit _unit;
    
    public IDevice Device { get; }
    public ProcessState State { get; }
    public ILogger Logger { get; }

    // 访问器
    public T GetExtension<T>(string key) => ...
}
```

### 3.2 业务处理器 (IoTBaseHandler)

继承自 `BaseBusinessHandler`，重写核心流程以适配工业场景。

```csharp
public abstract class IoTBaseHandler<TInput, TEntity, TOutput> 
    : BaseBusinessHandler<TInput, TEntity, TOutput, Guid>
{
    // 1. 安全检查 (强制校验)
    // 2. 逻辑判断 (F# Flow Logic - 是否可执行, 是否需重试)
    // 3. 交互检查 (非强制校验 - HMI 提醒)
    // 4. 执行设备操作 (带重试机制)
    // 5. 数据持久化
}
```

### 3.3 函数式流控 (F#)

在 `BusinessValidation` 中新增 IoT 模块，提供如下组合子：

*   `retry`: 定义重试策略 (次数, 间隔)。
*   `checkSafety`: 强制安全检查。
*   `interactive`: 定义需要人工确认的步骤。
*   `flow`: 串联整个采集/控制流程。

#### F# 伪代码示例

```fsharp
let acquisitionFlow = 
    flow {
        do! checkSafety "EmergencyStopNotPressed"
        do! checkDeviceStatus "Ready"
        do! interactive "ConfirmMaterialLoaded" // HMI 弹窗
        return! retry 3 (readSensor "Temperature")
    }
```

### 3.4 设备安全与日志

*   **安全**: 使用 `ValidationLevel.Mandatory`。一旦失败，Handler 捕获并执行 `Device.EmergencyStop()`。
*   **日志**: 自动记录每次 `Execute` 的输入、输出、设备状态、重试次数。

## 4. 接口定义

### IDevice
```csharp
public interface IDevice
{
    string DeviceId { get; }
    Task<bool> CheckSafetyAsync();
    Task EmergencyStopAsync();
    Task<T> ReadAsync<T>(string address);
    Task WriteAsync<T>(string address, T value);
}
```

## 5. 实现计划

1.  创建 `DevParadigm.IOT` 类库。
2.  定义 `IDevice` 及相关抽象。
3.  在 `BusinessValidation` 中添加 `IoT` 模块 (Flow Control)。
4.  实现 `IoTBaseHandler`，集成 F# 的校验结果与重试逻辑。
