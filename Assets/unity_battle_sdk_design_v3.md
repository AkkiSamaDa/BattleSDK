# Battle SDK 架构设计文档 v3

> **定位**：轻量化核心 + 可插拔功能模块。通过组合不同模块满足不同游戏的需求，模块可独立迭代，Core 长期稳定。

---

## 1. 总体目标

### 1.1 核心设计哲学

```
轻量 Core + 可插拔模块
```

- **Core** 只做一件事：提供稳定的战斗仿真内核和模块契约
- **模块** 负责所有具体功能：同步、战斗系统、表现、工具等
- **项目** 按需选用模块，通过 Adapter 层接入自身系统

### 1.2 SDK 目标

| 目标 | 说明 |
|------|------|
| 随搬随用 | 新项目引入 Package，实现 Adapter，选择模块组合，即可运行 |
| 按需裁剪 | 不需要的模块不引入，Core 之外没有强制依赖 |
| 高可替换 | 任意模块均可被自定义实现替换 |
| 不重复造轮子 | 官方标准模块覆盖大多数游戏的通用需求 |
| 可持续迭代 | 模块独立演进，不影响 Core 和其他模块 |

> **SDK 定位（v1）**
>
> **纯客户端库**：SDK 运行在 Unity 客户端进程中，不内置服务器运行时。
> - **单机 / 本地多人**：使用 `Sync.Local`，无需服务端，SDK 独立运行。
> - **联网权威服务端**：使用 `Sync.StateSync`；服务端需项目自行部署（Headless Unity 或 bare .NET 宿主，复用相同的仿真逻辑层）。SDK 通过 `IStateSyncTransport` 接口与服务端通信，不绑定任何传输层实现，服务端架构由项目决定。
>
> **接入前置条件**
>
> | 要求 | 说明 |
> |------|------|
> | Unity 版本 | 2022.3 LTS 或更高（Entities 1.x 最低要求）|
> | 必须启用的包 | `com.unity.entities` 1.x、`com.unity.burst`、`com.unity.mathematics` |
> | 团队知识要求 | 至少 1 名工程师熟悉 DOTS ECS + Burst 约束 |
> | 支持平台 | PC / Mobile / Console：Burst 完全支持，性能最优；WebGL：Burst Jobs 退回主线程执行（Unity 限制），功能完整但性能降级，不建议用于高实体数（> 200）场景 |
>
> 对于尚未接触 DOTS 的团队，学习成本分两档：
> - 有其他 ECS 框架经验（旧版 Unity ECS / Entitas / Arch 等）：**2–4 周**（主要是 Burst 约束和 DOTS API 差异）
> - 从零开始（无 ECS 经验）：**6–10 周**（ECS 范式转换 + Job 系统 + Burst 限制 + NativeContainer 生命周期管理）
>
> 建议无 ECS 经验团队先完成 `BattleSandbox` 的 Tutorial 关卡（预计 2–3 天），再评估是否引入完整 SDK。

### 1.3 v1 发布范围

> 文档描述了 Battle SDK 的完整终局架构。为避免"终局方案全量先行"风险，以下明确各模块的发布阶段。

| 模块 / 能力 | v1 首发 | v1.5 可选 | v2 路线图 |
|------------|:-------:|:--------:|:--------:|
| `core` | ✅ | | |
| `sync.local` | ✅ | | |
| `ecs.movement` | ✅ | | |
| `combat.attribute` | ✅ | | |
| `combat.skill` | ✅ | | |
| `combat.buff` | ✅ | | |
| `combat.hitbox` | ✅ | | |
| `input.unityinput` | ✅ | | |
| `presentation.viewbridge` | ✅ | | |
| `tools.debugger`（基础版）| ✅ | | |
| `sync.statesync` | | ✅ | |
| `combat.projectile` | | ✅ | |
| `gameworld.triggersystem` | | ✅ | |
| `tools.replay` | | ✅ | |
| `tools.snapshotdiff` | | ✅ | |
| `presentation.camerarig` | | ✅ | |
| 复杂玩法扩展模型（Section 10.4）| | ✅ | |
| Delta Snapshot（增量同步）| | | ✅ |
| Sync.Lockstep（完整帧同步）| | | ✅ |
| 全仿真预测 + 回滚（Rollback Netcode）| | | ✅ |
| `SnapshotMigrationTool` | | | ✅ |

> **v1 收敛原则**：v1 必做项确保覆盖"本地对战 + 单机验证"路径闭环。v1.5 可选项在 v1 稳定后按项目需求按需引入，不阻塞 Demo 验证。v2 路线图项均有前置依赖条件，在文档对应章节中注明。

### 1.4 v1 模块最小实现粒度

v1 首发范围确定了"有哪些模块"，本节进一步定义各模块 v1 交付的**最小可验收实现**，防止首发质量超出必要范围拖慢进度。

| 模块 | v1 最小实现（必须） | v1 暂缓（v1.5 补全）|
|------|-------------------|-------------------|
| `core` | BattleKernel / BattleBootstrap / BattleSession / IBattleModule 生命周期 / BattleCommand / BattleEvent 双层结构 / IEntityMapper / IBattleRandom（内置 XorShift）| Snapshot 校验 / 一致性 Diff |
| `sync.local` | 本地单机 Step 推进 / ICommandSource 驱动 / BattleEvent 广播 | 录像回放（由 tools.replay 负责）|
| `ecs.movement` | TransformComponent / RotationComponent / MoveSystem / RenderInterpolationSystem | PredictedOffsetComponent（StateSync 依赖，v1.5 随 StateSync 补入）|
| `combat.attribute` | AttributeComponent / 基础数值加减 / 伤害应用 | 复杂属性联动公式（可配置化）|
| `combat.skill` | SkillCastSystem / 基础技能状态机（Ready→Casting→Cooldown）/ ISkillEffectExecutor 调用 | 多段技能 / 技能打断 / 蓄力 |
| `combat.buff` | BuffApplySystem / 时限 Buff 计时 / 叠层管理 / IBuffTrigger 调用 | Buff 优先级排序 / 驱散规则 |
| `combat.hitbox` | HitboxLifetimeSystem / HitDetectSystem（AABB 碰撞）/ DamageRequestComponent ECB | 自定义形状 / IHitDetector 替换 |
| `input.unityinput` | UnityInput → BattleCommand 转换（Move / Jump / SkillCast）| 多设备支持 / 按键重映射 |
| `presentation.viewbridge` | IBattleQuery 实现 / EntitySnapshot 分发 / 基础 ViewBridge.Update | ViewBridge 事件过滤 / LOD 分级 |
| `tools.debugger` | Tick 日志 / BattleEvent 打印 / 基础 ImGui 面板 | HitboxVisualizer / 性能火焰图 |

> **使用原则**：v1 最小实现优先保证路径闭环（单机可运行、可调试），不追求功能完整。表格右列内容在 v1 阶段可留 stub 或 not-implemented 注释，不需要抛异常。

---

## 2. 设计原则

### 2.1 Core 极度轻量

Core 只包含"缺了什么都跑不起来"的最小集合，其余全部是模块。

### 2.2 模块平级

同步模块、战斗模块、表现模块、工具模块地位完全相同，没有哪类模块比其他模块"更核心"。

### 2.3 单向依赖

```
模块 → Core（允许）
模块 → 模块（允许，需显式声明依赖）
Core → 模块（禁止）
模块 → 项目代码（禁止）
```

### 2.4 双轨通信

| 场景 | 机制 |
|------|------|
| 高频数据交互（位置、状态查询） | 通过 `BattleKernel.Resolve<T>()` 拿接口直调 |
| 跨模块松耦合通知（事件、生命周期） | 事件总线（BattleEvent / ITickObserver） |

### 2.5 仿真约束（所有模块必须遵守）

- 禁止在仿真路径读 `UnityEngine.Input` / `Animator` / `Time.deltaTime`
- 禁止使用 `UnityEngine.Random`，随机数走 `IBattleRandom`
- 所有影响仿真的行为必须通过 `BattleCommand` 驱动
- 仿真计算顺序必须稳定（命中 / Buff / 死亡顺序不能抖动）
- 表现层禁止反向修改仿真状态

---

## 3. 整体架构

### 3.1 分层结构

```
┌──────────────────────────────────────────────────────────────┐
│                       Business Layer                         │
│            各项目业务：角色配置、关卡、UI、AI 等              │
│            只依赖 Core Abstractions，不依赖模块内部            │
└──────────────────────────────┬───────────────────────────────┘
                               │
┌──────────────────────────────┴───────────────────────────────┐
│                   Project Adapter Layer                      │
│   ProjectBattleBootstrap / ProjectCommandSource              │
│   ProjectViewBridge / ProjectConfigProvider                  │
│   ProjectNetworkAdapter                                      │
│   （各项目自己维护，不属于 SDK）                               │
└──────────────────────────────┬───────────────────────────────┘
                               │
┌──────────────────────────────┴───────────────────────────────┐
│                       Module Layer                           │
│                                                              │
│  Sync.Local ★  │  Sync.StateSync ★  │  Sync.Custom...       │
│  ─────────────────────────────────────────────────────────── │
│  ECS.Movement ★│  Combat.Attribute ★│  Combat.Skill ★       │
│  Combat.Buff ★ │  Combat.Projectile ★│ Combat.Hitbox ★      │
│  ─────────────────────────────────────────────────────────── │
│  Input.UnityInput ★  │  Input.AI ★                          │
│  ─────────────────────────────────────────────────────────── │
│  GameFlow.SpawnManager ★  │  GameFlow.RespawnSystem ★       │
│  GameFlow.RoundManager ★  │  GameFlow.ScoreTracker ★        │
│  ─────────────────────────────────────────────────────────── │
│  Presentation.ViewBridge ★│  Presentation.DamageNumbers ★   │
│  Presentation.HealthBar ★ │  Presentation.CameraRig.2D ★    │
│  Presentation.CameraRig.3D ★  │  Presentation.HitFeedback ★ │
│  ─────────────────────────────────────────────────────────── │
│  GameWorld.TriggerSystem ★                                   │
│  ─────────────────────────────────────────────────────────── │
│  Tools.Debugger ★  │  Tools.HitboxVisualizer ★              │
│  Tools.SnapshotDiff ★  │  Tools.Replay ★                    │
│                                                              │
│  ★ = 官方内置标准模块                                         │
└──────────────────────────────┬───────────────────────────────┘
                               │ 唯一稳定合约
┌──────────────────────────────┴───────────────────────────────┐
│                    Battle.Core (Kernel)                      │
│                                                              │
│  Abstractions  ─  所有跨层接口，长期稳定                      │
│  BattleWorld   ─  ECS 仿真内核                               │
│  BattleKernel  ─  模块注册中心 + 服务定位器                   │
│  BattleSession ─  生命周期容器                                │
│  Types         ─  BattleCommand / Snapshot / Event 基础类型  │
│  ECS.Core      ─  最小 ECS 组件集（无移动相关组件）           │
│                                                              │
└──────────────────────────────────────────────────────────────┘
```

### 3.2 运行时对象关系

```
BattleBootstrap.Build(config)
        │
        ▼
  BattleSession
  ├── BattleWorld       ← 仿真内核，只等模块来驱动
  ├── ISyncModule       ← 选用的同步模块（驱动 BattleWorld 的 Tick）
  ├── IBattleViewBridge ← 表现模块提供
  └── BattleKernel      ← 所有已注册模块和服务的容器
```

---

## 4. Core 详细设计

### 4.0 基础技术选型

#### ECS 实现：Unity DOTS（Entities 1.x）

| 项目 | 选择 |
|------|------|
| ECS 框架 | Unity Entities 1.x（DOTS）|
| 最低 Unity 版本 | 2022.3 LTS |
| 组件写法 | `IComponentData` struct |
| 系统写法 | `ISystem` + `[BurstCompile]` |
| 并行计算 | `IJobEntity` + Jobs + Burst |
| 向量类型 | `Unity.Mathematics`（`float2/3`，以及 Core 内置 `fp2/3`）|

**关键约束**：
- `BattleWorld.Step()` 在主线程驱动 SystemGroup 推进；System 内部可用 Burst Jobs 并行
- Burst 代码中不得出现托管类型（`string`、`class`、`delegate`）；需要托管交互时用 `NativeQueue<T>` 或 `UnsafeList<T>` 桥接
- IL2CPP 下不使用运行时反射；`[DisableAutoCreation]` 是唯一允许的 Attribute-based 系统控制手段
- 每个 `BattleSession` 对应一个独立的 DOTS `World` 实例，生命周期与 Session 绑定；多 Session 并存天然隔离

#### EntityId 语义

`BattleCommand`、`BattleEvent`、`IBattleQuery` 中的 EntityId 均指**游戏业务 ID**（`int`），不是 DOTS `Entity.Index`。

`BattleWorld` 内部维护双向映射表 `EntityRegistry`（`int ↔ Entity`），通过 `IEntityMapper` 接口暴露给模块。**任何公共接口中均不出现 DOTS `Entity` 类型**，DOTS Entity 是实现细节。

> **线程安全约束**：`IEntityMapper` 的写操作（Register / Unregister）不是线程安全操作，必须在主线程 Structural Change 安全点调用。Job 内只读查询通过只读快照传入，禁止在 Burst Job 内调用写操作。

#### System 执行顺序（命名 Phase）

```
BattleWorldGroup（由 BattleWorld 手动注册；每次 Step() 触发一次完整更新，运行频率 = Tick 率）
├── PreSimulationGroup    ← 命令消费 / Tick 计数推进
├── MovementGroup         ← ECS.Movement 系统
├── CombatGroup           ← Skill / Buff / Hitbox / Projectile
├── GameFlowGroup         ← SpawnManager / RoundManager / ScoreTracker
└── PostSimulationGroup   ← 事件收集（Burst 侧 blittable 事件 → 主线程 rich 事件）

RenderInterpolationGroup（独立于 BattleWorldGroup；由宿主每渲染帧单独驱动，不经过 Step()）
└── RenderInterpolationSystem ← 读时序单例计算插值系数，将仿真位置平滑写入 RenderTransformComponent
```

各模块 System 通过 `[UpdateInGroup]` 声明归属，Phase 内精细顺序用 `[UpdateBefore/UpdateAfter]`。Phase SystemGroup 类型定义在 `com.company.battle.core` 包内，所有模块遵守。

> **`RenderInterpolationGroup` 不属于 `BattleWorldGroup`**：前者需要每渲染帧（60Hz+）执行，后者由 Step() 驱动（20Hz）。两者分属同一 DOTS World 内的不同 SystemGroup，宿主在 `BattleSession.Update()` 内每帧单独触发 `RenderInterpolationGroup.Update()`，与仿真 Tick 解耦。

#### FixedPoint 数值系统

所有仿真层运算使用内置 `fp` 类型（Q31.32 定点数），表现层使用 `float`。

| 类型 | 说明 |
|------|------|
| `fp` | 标量，64-bit Q31.32 定点数，blittable，可在 Burst Job 中直接使用 |
| `fp2` / `fp3` | 定点向量，用于仿真层坐标、速度、方向 |
| `fpquat` | 定点四元数，用于仿真层旋转（保证确定性）；累积旋转后须显式 Normalize 防止精度漂移 |
| `fpmath` | 覆盖 `Unity.Mathematics` 同名方法的定点数版本 |

**规则**：
- 仿真 ECS 组件中所有坐标、速度、角度、属性、伤害值字段使用 `fp` / `fp2` / `fp3` / `fpquat`
- `BattleCommand` Payload 中涉及坐标/方向的字段使用 `fp2` / `fp3`
- 表现层（ViewBridge / CameraRig）使用 `float3`，从渲染专用组件中读取，不直接读仿真组件
- `fp` 字节布局（Q31.32 + `StructLayout.Sequential`）保证跨版本 Snapshot 序列化稳定，不引发迁移

**为什么不用 float**：float 在不同 CPU/编译选项下结果可能不同，帧同步场景下导致两端仿真分叉。即使当前只用状态同步，统一使用 `fp` 为未来接入帧同步保留可能性，且 Snapshot 格式不需要迁移。

#### 帧间渲染插值

仿真以固定 Tick 率运行（推荐 20Hz），渲染帧率更高（60Hz+）。两者解耦以避免位置卡帧。

```
仿真层（确定性）：TransformComponent（fp3 位置 + fpquat 旋转）
表现层（非确定性）：RenderTransformComponent（float3，仅供 ViewBridge / CameraRig 读取）

每次 Tick 完成后：ISyncModule 更新时序单例（LastTickTime / TickInterval）
每帧渲染：RenderInterpolationSystem 读时序单例计算插值系数，将仿真位置平滑写入 RenderTransformComponent

规则：ViewBridge 等表现层只读 RenderTransformComponent，禁止直接读仿真 TransformComponent。
```

---

### 4.1 Core 包含什么

```
Battle.Core/
├── Abstractions/           ← SDK 宪法，所有跨层接口，长期稳定
│   ├── IBattleWorld.cs
│   ├── ISyncModule.cs
│   ├── ICommandSource.cs
│   ├── IBattleViewBridge.cs
│   ├── IBattleModule.cs
│   ├── IBattleQuery.cs
│   ├── ITickObserver.cs
│   ├── IBattleEventBus.cs
│   ├── IBattleRandom.cs
│   ├── IBattleSnapshotSerializer.cs
│   ├── IEntityMapper.cs
│   ├── ISnapshotContributor.cs
│   └── IDefinitionProviders.cs
│
├── Runtime/
│   ├── BattleWorld.cs
│   ├── BattleKernel.cs
│   ├── BattleSession.cs
│   ├── BattleBootstrap.cs
│   ├── BattleTickClock.cs
│   ├── BattleEventQueue.cs
│   ├── EntityRegistry.cs
│   └── SnapshotBuildSystem.cs
│
├── Types/
│   ├── BattleCommand.cs
│   ├── BattleSnapshot.cs
│   ├── BattleSnapshotWriter.cs
│   ├── BattleEvent.cs
│   ├── BattleEventData.cs
│   └── FrameInput.cs
│
└── ECS/Core/               ← 最小组件集，适合所有游戏类型
    ├── EntityIdComponent.cs
    ├── CampComponent.cs
    ├── HealthComponent.cs
    ├── ShieldComponent.cs
    ├── StateTagComponent.cs
    └── LifeStateComponent.cs
```

> **ECS.Core 不包含移动相关组件**（TransformComponent / VelocityComponent 等），这些移入可选的 `ECS.Movement` 模块。卡牌游戏、棋盘游戏等不需要位置概念的项目无需引入。

#### IBattleRandom

确定性随机数接口，仿真层统一走此接口，禁止使用 `UnityEngine.Random`。

| 职责 | 说明 |
|------|------|
| 初始化 | 以 `BattleStartContext.RandomSeed` 为种子初始化（服务端下发或房主广播） |
| 随机数生成 | 提供整数、定点数、随机方向等确定性生成方法 |
| 状态导出 / 导入 | `ExportState()` 写入 Snapshot，`ImportState()` 在断线重连时还原随机序列 |

---

### 4.2 IBattleWorld（仿真内核接口）

`IBattleWorld` 是仿真内核的公共契约，`BattleWorld` 是其唯一内置实现。

| 操作 | 说明 |
|------|------|
| `Initialize(context)` | 注入 `BattleStartContext`，完成首帧仿真环境准备（Spawn 初始实体等） |
| `ApplyCommand` | 向当前 Tick 的输入队列写入一条命令 |
| `ApplyFrameInputs` | 批量写入某 Tick 的全部命令（StateSync 收到权威帧时使用） |
| `Step(tick)` | 推进一个 Tick；`tick` 必须等于 `CurrentTick + 1`，否则抛异常（防跳帧） |
| `ExportSnapshot(writer)` | 将当前仿真状态写入调用方持有的 writer（零 GC）|
| `ImportSnapshot(snapshot)` | 覆盖当前仿真状态（断线重连 / 预测校正） |
| `DrainEvents(output)` | 取出本 Tick 产生的所有事件，写入调用方复用的 buffer |
| `Reset()` | 销毁所有实体，还原随机状态到种子，Tick 重置为 0；之后必须调 `Initialize()` 或 `ImportSnapshot()` 才能再次 `Step()` |

---

### 4.3 IBattleModule（模块基础接口）

所有模块实现此接口，BattleKernel 按拓扑顺序管理生命周期。

**模块身份**：
- `ModuleId`：唯一字符串标识，用于依赖声明和错误信息
- `Dependencies`：声明依赖的其他模块 ModuleId；Build 时校验全部存在，缺失则快速失败

**生命周期（五阶段，顺序调用）**：

| 阶段 | 时机 | 典型操作 |
|------|------|---------|
| `OnInstall(kernel)` | Build 最早阶段，所有模块按拓扑顺序执行 | 向 Kernel 注册自己提供的服务（如注册 `ISnapshotContributor`、`IBattleRandom`）|
| `OnInitialize(session)` | 所有 OnInstall 完成后 | 创建 ECS System；此时 StartContext 尚未注入 |
| `OnStart(session)` | `IBattleWorld.Initialize(context)` 完成后 | 读取 StartContext 做运行时初始化（Spawn 初始实体、启动网络连接等）|
| `OnStop()` | `BattleSession.Dispose()` 逆序调用，在 OnDispose 之前 | 停止运行时行为（Tick 推进、网络监听）；与 OnStart 对称。**必须幂等**：`ISyncModule.Shutdown()` 提前终止时也会调用此方法，Dispose() 随后再次调用不得产生副作用 |
| `OnDispose()` | OnStop 之后 | 释放非托管资源（NativeContainer、网络连接、Timer 订阅等）|

---

### 4.4 ISyncModule（同步模块接口）

继承 `IBattleModule`，是驱动 `BattleWorld` Tick 的特殊模块。每个 Session 有且仅有一个 ISyncModule。

| 职责 | 说明 |
|------|------|
| `Update(deltaTime)` | 由 `BattleSession.Update()` 每帧调用；模块内部决定何时积累足够时间推进 `Step()` |
| `Shutdown()` | 提前终止 Tick 循环（如战斗提前结束），内部调用 `OnStop()`。正常流程走 `BattleSession.Dispose()` 即可 |

---

### 4.5 ITickObserver

只读观察接口，工具模块和表现模块订阅，不参与仿真。

| 回调 | 时机 |
|------|------|
| `OnBeforeTick(tick)` | Step() 执行前 |
| `OnAfterTick(tick, events)` | Step() 执行后，事件已转换为主线程 rich 格式；events 仅当次有效，禁止缓存引用 |
| `OnSnapshotExported(tick, snapshot)` | ExportSnapshot 完成后 |

---

### 4.6 IBattleQuery（只读状态查询）

供表现层（ViewBridge 60Hz 调用）查询仿真快照，所有方法均采用调用方复用 buffer 模式，避免高频分配。

| 查询 | 说明 |
|------|------|
| `CurrentTick` | 当前仿真 Tick |
| `TryGetEntity` | 查单个实体快照 |
| `GetAllEntities(output)` | 取全部实体快照 |
| `GetBuffs / GetSkills / GetProjectiles` | 取特定实体/全局的状态列表 |

---

### 4.7 BattleCommand 结构

| 字段 | 说明 |
|------|------|
| `Tick` | 目标 Tick |
| `EntityId` | 游戏业务 ID（非 DOTS Entity.Index）|
| `Type` | 命令类型（Move / Jump / Dash / SkillCast / Interact / UseItem / Custom 从 1000 起）|
| `Payload` | Union 结构，最大 32 bytes；坐标/方向字段使用 `fp2`/`fp3` 保证确定性 |

> **规则**：新增 Payload 类型不得超过 32 bytes 上限；Payload struct 布局变更属于 breaking change，需升 major 版本。

---

### 4.8 BattleEvent 双层结构

Burst Job 产生轻量 blittable 事件，跨越 Burst/托管边界后转为 rich 事件。

```
仿真路径（Burst Job 内）：
    产生 BattleEventData（blittable struct，无托管类型）
    写入 NativeQueue（线程安全）

Step() 完成后（主线程，PostSimulationGroup）：
    从 NativeQueue 取出所有 BattleEventData
    转换为 BattleEvent（rich struct，可含调试信息字符串等）
    写入 DrainEvents 的复用 buffer
    → IBattleEventBus.DispatchAll → ITickObserver.OnAfterTick
```

`BattleEventData` 固定字段：事件类型、来源/目标实体 ID、标志位（暴击/护盾破碎/致死等）、三个 64-bit 数据槽（含义由各事件类型注释约定）。

**关键规则**：`Step()` 内部**不回调**任何 EventBus 订阅者，消除"订阅者在 Tick 中调 ApplyCommand 导致递归 Step"的风险。

---

## 5. BattleKernel

服务定位器 + 模块注册中心。

**核心 API**：

| 操作 | 阶段 | 说明 |
|------|------|------|
| `Register<T>(impl)` | 启动前，主线程 | 注册服务，分两种语义：**单例接口**（`IBattleWorld`、`IBattleRandom`、`IBattleViewBridge` 等关键服务）重复注册时快速失败（抛异常），防止静默覆盖；**多贡献者接口**（`ISnapshotContributor`、`ITickObserver` 等）允许累积注册，`ResolveAll<T>` 取全部，`Resolve<T>` 取最后注册的实例 |
| `RegisterIfAbsent<T>(impl)` | 启动前，主线程 | **主要供 SDK 模块内部调用**：仅在 `T` 尚未被注册时才写入，已有实现则静默跳过，用于注册内置默认实现（如 Core 的 `BattleRandomImpl`）。**项目代码替换内置实现时应用 `Register<T>`（快速失败，意图明确）**；若项目误用 `RegisterIfAbsent`，当 SDK 模块也做软注册时后者会静默跳过，造成自定义实现不生效且无任何报错 |
| `AddModule(module)` | 启动前，主线程 | 注册模块；`GetOrderedModules()` 按拓扑排序返回 |
| `Resolve<T>()` | 运行期，主线程 | 取单一实现，无锁只读 |
| `ResolveAll<T>(output)` | 运行期，主线程 | 取全部实现（如取全部 ISnapshotContributor），output-buffer 模式 |

**线程安全模型**：

| 阶段 | 操作 | 线程 |
|------|------|------|
| Session 启动前 | Register / AddModule | 主线程，非线程安全 |
| Session 运行中 | Resolve | 主线程，无锁只读 |
| 网络接收线程 | Snapshot / 命令入队 | `ConcurrentQueue<T>`，不直接访问 Kernel |
| 主线程 Update | 从队列取出 → 调 ApplyCommand / ImportSnapshot | 主线程 |

**规则**：`BattleWorld.Step()` / `ApplyCommand()` / `ImportSnapshot()` **始终在主线程执行**，后台线程只允许向 `ConcurrentQueue` 写入。

### Kernel 使用治理规则

防止 Kernel 演变为隐式全局依赖容器的约束：

**1. 模块必须声明式依赖**
模块若在运行期 Resolve 其他模块的服务，必须在 `IBattleModule` 头部注释中显式标注（如 `[DependsOn: ISkillModule]`）。禁止在未声明依赖的情况下隐式 Resolve 其他模块的服务。

**2. Resolve 分阶段限制**

| 阶段 | 允许 Resolve 的范围 |
|------|-------------------|
| OnInstall / OnInitialize | Core 服务（`IBattleRandom`、`IEntityMapper` 等注册阶段需要的服务）|
| OnStart 后运行期 | Core 服务 + 本模块已声明依赖的模块服务 |
| Burst Job / IJobEntity 内部 | 禁止 Resolve，须在 OnStart 时缓存为 NativeContainer / 值类型后传入 |

**3. 分区约束**

| 接口类型 | 注册方 | 允许 Resolve 方 |
|---------|--------|--------------|
| Core 服务（`IBattleRandom`、`IBattleQuery` 等）| Core 模块 | 任意模块 |
| 功能模块服务（`ISkillModule`、`IBuffModule` 等）| 对应模块 | 仅声明了依赖的模块 |
| 项目 Adapter（`ICharacterDefinitionProvider` 等）| 项目 KernelConfigurator | 对应负责模块（不可跨模块传播）|

**4. Resolve 失败策略**
运行期 `Resolve<T>()` 未找到实现时抛异常（不返回 null），避免空引用沿调用链传播掩盖注册遗漏错误。

**5. Kernel 中只注册接口契约**
只注册 Abstractions 层定义的接口，不注册项目具体业务对象（角色表数据、关卡配置实例等）；业务数据通过 `ICharacterDefinitionProvider` 等接口访问。

**6. RegisterIfAbsent 的长期治理建议（代码层）**
`RegisterIfAbsent<T>` 与 `Register<T>` 外观相似但语义差异大：前者静默跳过已有实现，后者失败-快速失败。文档层面已将其标注为"SDK 内部专用"，但语言层面暂无强制约束。建议后续代码实现时：

- 将 `RegisterIfAbsent` 标记为 `internal`（仅在 SDK 包内可见），项目代码编译期即无法调用
- 或将方法名改为语义更明确的 `RegisterDefault<T>`，使误用概率降低
- 在 v1 实现阶段优先落地此约束，避免文档规范与代码 API 长期脱节

> 在代码约束落地前，code review checklist 中应包含："项目 KernelConfigurator 内是否误用了 `RegisterIfAbsent`？"

---

## 6. BattleBootstrap

负责将配置转化为一个可运行的 `BattleSession`。

### 6.1 启动四阶段流程

```
Build(config)
  │
  ├─ [Phase 0] KernelConfigurator  ← 调用 config.KernelConfigurator 回调（若有）
  │                                   项目注册模块和服务（AddModule / Register<T>）
  │                                   此时 Kernel 为空；在所有 OnInstall 之前执行，
  │                                   保证项目自定义实现先于 SDK 内置默认实现注册
  │
  ├─ [Phase 1] OnInstall     ← 所有模块按拓扑顺序向 Kernel 注册服务
  │                             SDK 内置模块通过 RegisterIfAbsent<T> 注册默认实现
  │                             保证任意模块在 OnInitialize 时都能 Resolve 到其他模块提供的服务
  │
  ├─ [Phase 2] OnInitialize  ← 构建 BattleSession；模块创建 ECS System
  │                             StartContext 此时尚未注入，禁止在此读取 Players / MapId 等字段
  │
  ├─ [Phase 3] Initialize    ← 将 StartContext 注入 BattleWorld
  │                             必须在所有 System 创建完毕后调用
  │                             同时将 StartContext 注册到 Kernel（模块可通过 Resolve 取到）
  │
  └─ [Phase 4] OnStart       ← 通知各模块 context 已就绪
                                模块可读取 Players / MapId / RandomSeed 等完整信息
```

### 6.2 BattleConfig 字段

| 字段 | 说明 |
|------|------|
| `SessionId` | 调试标识，默认自动生成 |
| `Kernel` | 留空则创建空 Kernel |
| `KernelConfigurator` | 注册模块和服务的回调（典型接入点） |
| `StartContext` | 战斗初始参数；为 null 时 Build 抛异常（快速失败） |
| `InjectWorld` | 测试时注入已有 DOTS World 实例，生产留 null 自动创建。**生命周期归属**：注入的 World 由调用方管理，`BattleSession.Dispose()` 不销毁它；留 null 自动创建的 World 由 Session 负责销毁 |

### 6.3 BattleStartContext 字段

| 字段 | 说明 |
|------|------|
| `MapId` | 地图/场景标识（SpawnManager 按此选出生点）|
| `TickRate` | 仿真频率，推荐 20Hz |
| `Players` | 玩家列表（EntityId / CampId / CharacterId / IsAI / IsLocalPlayer）|
| `TimeLimitSecs` | 0 = 无限制 |
| `KillLimit` | 0 = 无限制 |
| `RuleMode` | 对应 IWinCondition key（如 "LastAlive" / "KillLimit"）|
| `RandomSeed` | 服务端生成后下发（状态同步）或房主广播（本地多人）|
| `Extra` | 项目自定义扩展数据；**须在 `KernelConfigurator` 中显式注册到 Kernel**，否则模块 Resolve 时将抛异常。`KernelConfigurator` 是 Extra 注册的唯一合法时机，不应推迟到 OnInstall / OnStart 中。注册示例：`KernelConfigurator` 的 `Action<BattleKernel>` 回调通过闭包捕获外层 `startContext`，在回调内调 `kernel.Register<MyRuleConfig>(startContext.Extra as MyRuleConfig)`（回调签名只有 `kernel` 参数，`startContext` 须由外层作用域闭包传入，不能从 Kernel 中取——此时 context 尚未注入）|

> `BattleStartContext` 是 class（非 struct）：包含引用字段，struct 语义会造成意外浅拷贝。

### 6.4 BattleSession 生命周期

| 方法 | 说明 |
|------|------|
| `Start()` | 校验 ISyncModule 已注册（否则抛异常），标记 Session 进入运行状态 |
| `Update(deltaTime)` | 每帧调用，委托给 ISyncModule.Update()，由 SyncModule 决定 Tick 推进时机 |
| `Dispose()` | 逆序调用各模块 OnStop → OnDispose，再销毁 DOTS World；逆序保证被依赖模块在依赖者之后清理 |

### 6.5 测试用法

```
BattleSessionBuilder 是 BattleBootstrap.Build() 的流式语法糖（仅测试场景使用）：
  BattleSessionBuilder.ForTest()
    .WithModule(...)
    .Register<T>(...)
    .Build(testStartContext)
```

> 生产代码推荐直接使用 `BattleBootstrap.Build(config)` 以使配置过程显式可见。

---

## 7. 标准模块库

官方提供的模块，覆盖大多数游戏的通用需求，拿来即用，按需组合。

---

### 7.1 同步模块（Sync）

#### Sync.Local ★

纯单机本地模式。

```
ICommandSource → BattleCommand → BattleWorld.Step → BattleEvent → ViewBridge
```

用途：单机游戏 / 战斗沙盒 / 编辑器预览 / 自动化测试

**依赖**：仅 Core

#### Sync.StateSync ★

服务端权威状态同步。

**服务端**（项目自行部署，不在 SDK 范围）：接收命令 → 权威 Step → 定时广播 Snapshot + 关键事件

> 服务端复用客户端相同的仿真逻辑层（Core + 模块），运行于 Headless Unity 或 bare .NET 宿主；传输层由项目通过 `IStateSyncTransport` 实现对接。

**客户端（v1 预测模型：仅表现层位置预测，不做全仿真回滚）**：

```
【组件职责划分】
  TransformComponent（仿真层，fp3）  ← 仿真权威，Step() 写入，不参与预测
  PredictedOffsetComponent（表现层，float3）← 本地预测偏移，StateSync 写入
  RenderTransformComponent（表现层，float3）← ViewBridge / CameraRig 只读此字段
  RenderInterpolationSystem 每帧：RenderTransformComponent = Lerp(仿真位置) + PredictedOffset

预测阶段（收到自己的 Move 命令后）：
  将预测方向偏移写入 PredictedOffsetComponent，不触发 Step，不修改仿真状态
  RenderInterpolationSystem 在下一渲染帧自动叠加此偏移，两套写入路径无冲突

校正阶段（收到权威 Snapshot 后）：
  比较权威位置与当前渲染位置（仿真插值 + PredictedOffset）的差值
  差值 < 阈值（0.3 fp 单位）：Lerp 平滑收敛 PredictedOffset 至 0（3-5 帧过渡）
  差值 ≥ 阈值：ImportSnapshot 强制对齐，PredictedOffset 直接清零，允许轻微视觉跳变

非位置类状态（HP / Buff / 技能）：客户端不预测，等权威 BattleEvent 到达后更新表现层

适用场景：RTT < 100ms（局域网 / 同城对战）
局限：> 150ms 高延迟场景偏移明显，需切换全仿真预测（v2 路线图）
```

**IStateSyncTransport**（项目实现，注入 StateSync 模块）：

| 操作 | 方向 | 说明 |
|------|------|------|
| `SendCommand` | 客户端 → 服务端 | 发送本地输入 |
| `OnCommandReceived` | 服务端 → 客户端 | 权威命令（含其他玩家输入）|
| `OnSnapshotReceived` | 服务端 → 客户端 | 定时权威 Snapshot |
| `OnEventsReceived` | 服务端 → 客户端 | 权威关键事件 |
| `OnConnectionChanged` | 网络层 | 断线重连通知（重连成功时触发 ImportSnapshot）|

> 网络线程触发的回调通过 `ConcurrentQueue` 桥接到主线程后消费，不直接调用 Kernel / BattleWorld API。

**扩展点**：

| 接口 | 说明 |
|------|------|
| `ISnapshotFilter` | 按玩家过滤 Snapshot（迷雾战争、信息隐藏场景）；未注册时广播完整 Snapshot |

**依赖**：core, sync.local（StateSync 复用 Local 做客户端本地仿真推进，在权威 Snapshot 到达前保持本地仿真）

#### StateSync → Lockstep 演进路线

fp + 确定性约束承担了较高的工程成本，v1 的直接收益是：录像回放完整、断线重连可靠、一致性校验可用。完整 lockstep 收益（极低带宽、彻底消除权威偏差）在 v2 路线图中实现。

> **fp + 确定性约束是为了长期演进能力（lockstep / replay / 一致性校验），不是为了 v1 StateSync 的直接性能提升。** 团队在 Sprint Review 中应以"预埋演进能力"而非"当前直接性能"来衡量这部分工程投入的 ROI。

**已为 Lockstep 预埋的能力**

| 能力 | 状态 | 说明 |
|------|------|------|
| 仿真层确定性（fp / IBattleRandom / 无全局可变状态）| ✅ v1 已有 | Lockstep 的根本前提 |
| BattleCommand 帧绑定结构 | ✅ v1 已有 | 可直接复用为 lockstep 帧输入格式 |
| ExportSnapshot / ImportSnapshot | ✅ v1 已有 | 用于校验点对齐和断线恢复 |
| 模块系统 + 生命周期 | ✅ v1 已有 | 切 lockstep 时仅需新增 Sync.Lockstep 模块，不改现有模块 |

**切 Lockstep 还需补充（v2 路线图）**

| 能力 | 说明 |
|------|------|
| 帧输入收集与广播 | 所有客户端同一 Tick 的输入收齐后再推进 Step |
| 固定 Step 等待逻辑 | 阻塞 Tick 推进直至本帧全部玩家输入到达 |
| 完整仿真回滚（Rollback Netcode）| 非仅表现层偏移，需要回退 ECS 世界状态到指定 Tick |
| Input Delay 策略 | 平衡延迟与回滚频率的调参机制 |
| `Sync.Lockstep` 模块 | 新增独立包，复用 Core + 现有模块，替换 `Sync.StateSync` |

---

### 7.2 ECS 扩展模块

#### ECS.Movement ★

为有位移需求的游戏提供移动相关组件和系统。无位移的游戏（卡牌、棋盘）不需要引入。

**提供组件**：

| 组件 | 说明 |
|------|------|
| `TransformComponent` | 仿真位置（fp3）+ 上一帧位置（供渲染插值用）|
| `RotationComponent` | 仿真朝向（fpquat，确定性）|
| `VelocityComponent` | fp3 线速度 + fp 角速度 |
| `MoveConfigComponent` | 速度上限、Is2D 标志 |
| `RenderTransformComponent` | 表现层专用（float3），由 RenderInterpolationSystem 写入；ViewBridge / CameraRig 只读此组件 |
| `PredictedOffsetComponent` | 表现层专用（float3），StateSync 写入本地预测偏移；RenderInterpolationSystem 将其叠加到插值结果上，不参与仿真 |
| `RenderTimingSingleton` | World 内唯一，记录 LastTickTime 和 TickInterval；ISyncModule 在每次 Step 完成后更新 |

**提供系统**：

| 系统 | Phase | 说明 |
|------|-------|------|
| `MoveSimulationSystem` | MovementGroup | 更新 TransformComponent；Is2D=true 时强制忽略 Z 轴 |
| `AirborneSimulationSystem` | MovementGroup | 空中物理 |
| `GroundCheckSystem` | MovementGroup | 落地检测 |
| `ExternalForceSystem` | MovementGroup | 外力（击退等）|
| `RenderInterpolationSystem` | RenderInterpolationGroup | 每渲染帧读时序单例计算插值系数，将仿真位置平滑写入 RenderTransformComponent |

**2D 项目说明**：`MoveConfigComponent.Is2D = true`，`MoveSimulationSystem` 每 Tick 强制清零 Z 轴速度和位移，由代码保证而非约定。坐标统一使用 `fp3`，2D 游戏 Z 值固定为初始层级值（仅用于 Sprite SortingOrder）。

**依赖**：仅 Core

---

### 7.3 战斗模块（Combat）

拆分为 5 个独立子模块，按需引入，互相之间有显式依赖声明。

```
必要依赖链（→ 表示 depends on）：
  Combat.Skill → Combat.Attribute
  Combat.Buff  → Combat.Attribute

独立可用（仅 depends: core）：
  Combat.Hitbox      optional: Combat.Attribute（接入伤害公式时声明）
  Combat.Projectile  无战斗子模块依赖（弹幕游戏可单独引入）
```

#### Combat.Attribute ★

属性系统，战斗数值的基础。

**提供**：基础属性组件（固定值）、运行时属性组件（含修正值）、属性重建系统

**扩展点**：`IDamageFormula`（伤害公式），`IAttributeModifier`

**依赖**：ECS.Core

#### Combat.Skill ★

技能框架，数据驱动。

**提供**：技能装载组件、运行时状态组件、CD Buffer、技能启动/相位推进/效果触发/打断系统

**中断策略**：

| 类型 | 触发条件 | 行为 |
|------|---------|------|
| `ForcedInterrupt` | 受击致死、`LifeState = Dead` | 无条件强制结束，进入 Recovery 阶段 |
| `SoftInterrupt` | 主动取消（玩家操作）| 可被技能定义的 `NoSoftCancel` 标志屏蔽（如霸体）|
| `ChainInterrupt` | 取消后摇接下一技能 | 仅在当前技能进入 Recovery 阶段后有效 |

**扩展点**：`ISkillDefinitionProvider`、`ISkillEffectExecutor`、`ISkillInterruptRule`

**依赖**：Combat.Attribute

#### Combat.Buff ★

Buff / Debuff 系统，支持叠加、过期、响应式触发。

**提供**：Buff Buffer、修正器 Buffer、Buff 申请组件、Buff 添加 / Tick / 过期 / 修正应用系统

**扩展点**：`IBuffDefinitionProvider`、`IBuffTrigger`（被动/响应式 Buff）

**依赖**：Combat.Attribute

#### Combat.Projectile ★

抛射物系统，可独立使用（弹幕游戏不需要 Skill/Buff 也能用）。

**提供**：抛射物组件、生命周期组件、碰撞过滤组件、移动系统、生命周期系统

**扩展点**：`IProjectileDefinitionProvider`

**依赖**：ECS.Core（不依赖 Attribute/Skill/Buff）

#### Combat.Hitbox ★

判定盒系统，命中检测与伤害结算。

**提供**：Hitbox / Hurtbox 组件、判定盒生命周期 / 命中检测 / 命中结算 / 伤害应用 / 护盾吸收 / 死亡结算系统

**多命中处理**：HitDetectSystem 通过 Burst Job 并行检测，命中结果以 `DynamicBuffer` 追加方式记录（支持同 Tick 内同一目标被多个 Hitbox 命中），ECB 在 CombatGroup 末尾统一提交，HitResolveSystem 消费后清空 Buffer。

**扩展点**：

| 接口 | 说明 |
|------|------|
| `ITargetSelector` | 目标筛选策略 |
| `IHitDetector` | 碰撞检测实现，2D/3D 在此切换；内置 Hitbox2DDetector（矩形/圆形，忽略 Z）和 Hitbox3DDetector（AABB/球体）|

**依赖**：ECS.Core；与 Combat.Attribute 配合时可接入伤害公式

---

### 7.4 输入模块（Input）

#### Input.UnityInput ★

把 Unity Input System 接入 `ICommandSource`，支持键盘 / 手柄 / 触屏。

**提供**：`UnityInputSource`、`InputActionConfig`（ScriptableObject，配置按键映射）

**依赖**：仅 Core

#### Input.AI ★

AI 命令源，驱动 AI 角色自动操作。内置简单行为树，可替换为项目自己的 AI 逻辑。

**提供**：`AICommandSource`、`IAIBehavior`（扩展点）、内置 `RandomAIBehavior` / `ChaseAndAttackAIBehavior`

**依赖**：仅 Core

---

### 7.5 游戏流程模块（GameFlow）

#### GameFlow.SpawnManager ★

实体生成管理，处理出生点、生成队列、初始化参数注入。

**提供**：`ISpawnStrategy`（扩展点）、`SpawnRequest` / `SpawnSystem`、内置 `FixedPointSpawn` / `RandomAreaSpawn`

**依赖**：ECS.Core

#### GameFlow.RespawnSystem ★

死亡重生逻辑：监听 `EntityDiedEvent` → 倒计时 → 在指定位置复活。

**提供**：重生配置组件（倒计时时长、复活点）、`RespawnSystem`

**依赖**：ECS.Core；建议配合 GameFlow.SpawnManager

#### GameFlow.RoundManager ★

回合 / 局面状态机：`Waiting → Countdown → Battle → Settling → End`。

**提供**：`IRoundStateListener`（扩展点）、`RoundStartedEvent` / `RoundEndedEvent` / `BattleResultEvent`、内置规则 `KillLimitRule` / `TimeLimitRule` / `LastAliveRule`

**扩展点**：`IWinCondition`（自定义胜负判定）

**依赖**：ECS.Core

#### GameFlow.ScoreTracker ★

战斗统计：击杀 / 死亡 / 助攻 / 伤害输出 / 承受伤害。

**提供**：`PlayerStatsComponent`、监听 `EntityDiedEvent` / `DamageAppliedEvent` 自动统计、`IStatsSnapshot`（结算导出）

**依赖**：ECS.Core

---

### 7.6 表现模块（Presentation）

#### Presentation.ViewBridge ★

`IBattleViewBridge` 的标准实现，管理 `BattleEntityView` 生命周期，把 `BattleEvent` 分发给各 View 对象。

**提供**：`DefaultBattleViewBridge`、`BattleEntityView`（View 基类）、`IEntityViewFactory`（扩展点）

**依赖**：仅 Core

#### Presentation.DamageNumbers ★

飘字：命中时在屏幕上弹出伤害数字 / 治疗数字 / 状态提示。

**提供**：监听 `DamageAppliedEvent` / `HealAppliedEvent` / `BuffAddedEvent`、`IDamageNumberStyle`（扩展点）

**依赖**：Presentation.ViewBridge

#### Presentation.HealthBar ★

血条 UI，跟随 Entity 世界坐标，自动响应 HP 变化。

**提供**：监听 `DamageAppliedEvent` / `HealAppliedEvent` 驱动血条动画、`IHealthBarStyle`（扩展点）

**依赖**：Presentation.ViewBridge；ECS.Movement（读 RenderTransformComponent 确定屏幕坐标）

#### Presentation.CameraRig.3D ★

3D 相机：透视相机跟随主角、死亡时切换观战视角、受击震动。

**提供**：`CameraFollowBehavior3D` / `CameraShakeBehavior`、`ICameraTarget`（扩展点）

**依赖**：Core 事件；ECS.Movement（读 RenderTransformComponent）

#### Presentation.CameraRig.2D ★

2D 相机：正交相机跟随主角、边界限制、受击震动。

**提供**：`CameraFollowBehavior2D`（支持边界 Clamp）/ `CameraShakeBehavior`、`ICameraTarget`（与 3D 变体共用接口）、`CameraBounds2D`

**依赖**：Core 事件；ECS.Movement（读 RenderTransformComponent）

#### Presentation.HitFeedback ★

受击表现：闪白 / 击退位移 / 受击音效触发。

**提供**：监听 `HitConfirmedEvent` / `DamageAppliedEvent`、`IHitFeedbackStyle`（扩展点）

**依赖**：Presentation.ViewBridge

---

### 7.7 工具模块（Tools）

工具模块均通过 `ITickObserver` + `IBattleQuery` 观察仿真，不侵入任何仿真逻辑。

#### Tools.Debugger ★

运行时调试面板：Tick 计数 / Entity 列表 / Buff 状态 / Event 流 / 命令流。

**依赖**：仅 Core

#### Tools.HitboxVisualizer ★

判定盒可视化：实时渲染 Hitbox / Hurtbox 的范围和状态。

**依赖**：Combat.Hitbox

#### Tools.SnapshotDiff ★

快照对比：展示两个 Snapshot 之间的字段差异，用于调试同步问题。

**依赖**：仅 Core

#### Tools.Replay ★

战斗录制与回放。录制时记录每 Tick 的输入命令；回放时以录制文件作为 `ICommandSource` 驱动 `Sync.Local` 重跑仿真。

**用途**：玩家录像回看 / 死亡回放 / 线上 bug 复现 / 仿真确定性验证

**依赖**：Sync.Local

---

### 7.8 世界交互模块（GameWorld）

#### GameWorld.TriggerSystem ★

机关触发系统。管理场景中的触发器（压力板、开关、感应区）和响应目标（门、升降台、传送点），支持多对多链接和任意激活条件。

**提供**：

| 组件/系统 | 说明 |
|---------|------|
| `TriggerComponent` | 触发源（感应区范围、激活条件）|
| `TriggerLinkComponent` | 触发源 → 响应目标，支持多对多 |
| `WorldStateComponent` | 持久记录机关已激活状态（**必须**写入 Snapshot，否则断线重连/Replay 中间起播时机关状态丢失）|
| `TriggerSystem` | 每 Tick 检测条件，派发 `TriggerActivatedEvent` / `TriggerDeactivatedEvent` |

**扩展点**：`ITriggerCondition`（自定义激活条件）、`ITriggerResponse`（自定义响应行为）

**与战斗融合示例**：
```
玩家普攻命中弱点实体 → HitConfirmedEvent
  → ITriggerCondition：检查是否绑定机关
  → TriggerActivatedEvent
  → ITriggerResponse：打开对应的门
```

**依赖**：ECS.Core

---

## 8. 推荐模块组合

### 8.1 单机动作游戏 / 战斗沙盒

```
ECS.Core + ECS.Movement + Sync.Local
Combat.Attribute + Skill + Buff + Hitbox
Input.UnityInput
GameFlow.SpawnManager + RoundManager
Presentation.ViewBridge + DamageNumbers + HealthBar + HitFeedback
Tools.Debugger + HitboxVisualizer
```

### 8.2 本地多人派对游戏

```
在 8.1 基础上：
+ Combat.Projectile
+ GameFlow.RespawnSystem + ScoreTracker
+ Presentation.CameraRig.3D（3D）或 CameraRig.2D（2D）
+ Tools.Replay（死亡回放）
```

### 8.3 联网竞技游戏（状态同步）

```
在 8.2 基础上：
- Sync.Local
+ Sync.StateSync
+ Tools.SnapshotDiff（联调使用）
（可选）+ ISnapshotFilter 实现（如需迷雾战争）
```

### 8.4 弹幕射击

```
ECS.Core + ECS.Movement + Sync.Local
Combat.Projectile（只需这一个战斗子模块）
Input.UnityInput
GameFlow.SpawnManager
Presentation.ViewBridge + HitFeedback
Tools.Debugger
```

### 8.5 回合制游戏

```
ECS.Core（不需要 ECS.Movement）
自定义 TurnBasedSyncModule（实现 ISyncModule）
Combat.Attribute + Skill + Buff
Input.UnityInput（或自定义卡牌/菜单输入）
GameFlow.RoundManager + ScoreTracker
Presentation.ViewBridge + DamageNumbers
```

### 8.6 即时战斗 + 解谜游戏（2D/3D）

```
ECS.Core + ECS.Movement + Sync.Local
Combat.Attribute + Skill + Buff + Hitbox
  （IHitDetector：2D → Hitbox2DDetector，3D → Hitbox3DDetector）
Combat.Projectile（可选，机关/陷阱类抛射物）
Input.UnityInput
GameFlow.SpawnManager + RoundManager
GameWorld.TriggerSystem（机关/关卡触发器）
Presentation.ViewBridge + DamageNumbers + HitFeedback + CameraRig.2D/3D
Tools.Debugger + HitboxVisualizer
```

---

## 9. 通用性验证结论

| 游戏类型 | 适配度 | 关键点 |
|---------|--------|--------|
| 派对 / 动作游戏（3D） | ✅ 完全适配 | 设计原点，开箱即用 |
| 派对 / 动作游戏（2D） | ✅ 完全适配 | Is2D 模式，Hitbox2DDetector，CameraRig.2D |
| 即时战斗 + 解谜（2D/3D）| ✅ 适配 | GameWorld.TriggerSystem 通过 BattleEvent 与战斗联动 |
| 联网竞技（MOBA 等） | ✅ 适配 | StateSync + ISnapshotFilter（迷雾战争）|
| 回合制 RPG | ✅ 适配 | 自定义 TurnBasedSyncModule |
| 弹幕射击 | ✅ 适配 | 只取 Combat.Projectile |
| 卡牌 / 棋盘游戏 | ✅ 适配 | 不引入 ECS.Movement，自定义 Combat 模块 |

### 性能基准参考（估算，以 20Hz Tick 率为基准）

| 平台 | 动态实体上限（参考） | 单 Tick 主线程耗时（参考）|
|------|-------------------|-----------------------|
| PC（中高端） | ≤ 1000 | ≤ 1ms |
| 移动端（中端，骁龙 7 系 / A15 同级） | ≤ 300 | ≤ 2ms |
| 移动端（低端） | ≤ 100 | ≤ 3ms |
| WebGL（Burst Jobs 退主线程） | ≤ 100 | 不建议作为性能敏感目标 |

> 以上为含 ECS.Movement + Combat 全家（Skill / Buff / Hitbox）+ 碰撞检测的综合估算。项目上线前应以 `Tools.Debugger` + Unity Profiler 在目标机型实测。

---

## 10. 扩展点分级

### 一级（项目必接）

| 接口 | 说明 |
|------|------|
| `ICommandSource` | 输入来源 |
| `IBattleViewBridge` | 表现桥接（或直接用 Presentation.ViewBridge） |
| `ISkillDefinitionProvider` | 技能配置（用 Combat.Skill 时必接）|
| `IBuffDefinitionProvider` | Buff 配置（用 Combat.Buff 时必接）|
| `ICharacterDefinitionProvider` | 角色配置 |

### 二级（按玩法定制）

| 接口 | 说明 |
|------|------|
| `ISkillEffectExecutor` | 技能效果执行逻辑 |
| `IBuffTrigger` | 被动 / 响应式 Buff |
| `ITargetSelector` | 目标筛选策略 |
| `IDamageFormula` | 伤害公式 |
| `IAIBehavior` | AI 行为策略 |
| `IWinCondition` | 自定义胜负判定 |
| `ISpawnStrategy` | 实体生成策略 |
| `ITriggerCondition` | 自定义机关激活条件 |
| `ITriggerResponse` | 自定义机关触发响应 |

### 三级（高级替换）

| 接口 | 说明 |
|------|------|
| `ISyncModule` | 完全自定义同步模式 |
| `ISnapshotFilter` | Snapshot 按玩家过滤（迷雾战争）|
| `IHitDetector` | 替换碰撞检测实现（2D/3D 切换或自定义形状）|
| `IBattleRandom` | 替换随机数实现 |
| `IBattleSnapshotSerializer` | 替换序列化方案 |
| `IEntityViewFactory` | 自定义 View 创建逻辑 |

> **三级替换操作方式**：SDK 内置实现通过 `RegisterIfAbsent<T>` 注册（见 Section 5），因此项目只需在 `KernelConfigurator` 回调中提前调用 `kernel.Register<T>(myImpl)` 即可完成覆盖，无需修改 SDK 源码。`KernelConfigurator` 在 `Build` Phase 0 执行（早于 Phase 1 OnInstall），保证自定义实现先于内置默认实现注册。

### 10.4 复杂玩法扩展模型

以上三级扩展点覆盖了通用战斗规则场景。对于派对/角色型游戏的强差异化玩法，以下四类扩展点单独定义，避免角色机制复杂化后突破现有模块边界。

> **实现阶段**：接口定义和注册机制在 v1 的 Abstractions 层中预留；具体实现随首批角色差异化玩法在 v1.5 落地。

#### IPassiveAbility

角色专属被动能力。与 `IBuffTrigger` 的区别：Buff 是临时状态（有时限、可叠加、可驱散），Passive 是角色固有能力（随角色存在，不受驱散，不需计时器）。

```csharp
public interface IPassiveAbility
{
    string AbilityId { get; }
    void OnInstall(int entityId, BattleKernel kernel);    // 角色生成时激活
    void OnUninstall(int entityId, BattleKernel kernel);  // 角色消亡时清理
}
```

注册方式：在 `ICharacterDefinitionProvider` 提供的角色定义中声明 `PassiveAbilities[]`，由 Character 模块在 `OnStart` 时批量调用 `kernel.Register<IPassiveAbility>(ability)` 安装。

#### ICharacterMechanicExtension

角色私有机制扩展点，承载无法用通用 Skill / Buff 描述的特殊玩法（变身、抓取、附体、多形态切换、特殊物理交互等）。

```csharp
public interface ICharacterMechanicExtension
{
    string CharacterId { get; }
    void OnTick(int entityId, int tick, EntityManager em);              // 每 Tick 驱动
    void OnCommand(int entityId, in BattleCommand cmd, EntityManager em); // 处理角色专属命令
}
```

> **高权限扩展点**：此接口直接暴露 `EntityManager`，实现方可对 ECS 世界进行任意读写。使用规范：
> - 仅用于无法通过 Skill / Buff / IPassiveAbility 实现的角色专属机制，通用逻辑必须走标准模块
> - 所有实现须经 code review 严格审查，禁止在此处旁路 SDK 的确定性约束（禁止读 `UnityEngine` 运行时状态、禁止调用非确定性 API）
> - ECS 写操作需遵守 Structural Change 规则：在 Sync Point 处执行，或通过 ECB 延迟提交，不得在 Burst Job 内直接 Structural Change

#### IEventResponseChain

多阶段被动联动：A 事件触发 B 行为触发 C 事件的链式响应，避免在 `OnBuffApplied` / `OnSkillHit` 里写大量 if 分支。

```csharp
public interface IEventResponseChain
{
    BattleEventType ListenTo { get; }
    // 返回 true = 消费此事件（后续 Chain 不再响应）；false = 透传
    bool OnEvent(in BattleEventData evt, BattleKernel kernel);
}
```

注册方式：`kernel.Register<IEventResponseChain>(chain)`（多贡献者），按注册顺序依次调用，支持消费机制。

#### IRuleOverride

局部规则覆盖：标准公式不适用时的 hook（无敌帧、伤害免疫条件、特殊碰撞规则）。

```csharp
public interface IRuleOverride
{
    // 返回 null = 不覆盖，走标准逻辑；非 null = 覆盖结果
    DamageResult? OverrideDamage(int attackerId, int targetId, in DamageContext ctx);
    bool?         OverrideHitDetection(int hitboxOwnerId, int targetId);
}
```

#### 扩展点执行顺序与冲突治理

以上四类扩展点在同一 Tick 内的执行顺序及冲突处理规则如下：

**执行顺序（每 Tick 内固定）**

```
1. ICharacterMechanicExtension.OnTick   ← 角色私有机制最先驱动（可写 ECS 组件）
2. 标准仿真系统（Skill / Buff / Hitbox / Movement...）
3. IPassiveAbility 响应（由仿真系统内部在特定事件点调用）
4. IRuleOverride 查询（伤害公式 / 命中检测时即时查询）
5. IEventResponseChain 触发（PostSimulationGroup 内，BattleEventData 收集后）
6. BattleEvent 广播（Step() 完成后）
```

**IRuleOverride 多实现冲突规则**

同一目标可能同时存在多个 `IRuleOverride` 实现（角色被动 + 地形效果 + 特殊状态）。冲突处理采用**首个非 null 返回优先**原则（而非叠加）：

```
foreach IRuleOverride override in kernel.ResolveAll<IRuleOverride>():
    result = override.OverrideDamage(...)
    if result != null: return result   // 第一个覆盖生效，后续跳过
return standardDamageFormula(...)      // 无覆盖时走标准公式
```

> 注册顺序决定优先级。优先级敏感的实现应在 `KernelConfigurator` 中最后注册（最早被查询）。

**IEventResponseChain 防循环规则**

链式触发可能形成"A 触发 B、B 触发 A"的无限循环。防护机制：

- 每个 `BattleEventData` 携带 `ChainDepth`（int，初始为 0）
- `IEventResponseChain.OnEvent` 产生新事件时，新事件 `ChainDepth = 当前事件 ChainDepth + 1`
- `ChainDepth ≥ 8` 时，新事件被静默丢弃并写入 `BattleDebugLog`（不抛异常，保证仿真不中断）
- 禁止在 `OnEvent` 内直接调用 `ApplyCommand` 或触发新的 `Step()`，只允许向 `NativeQueue` 写入新的 `BattleEventData`

**IPassiveAbility 与 IBuffTrigger 的边界**

两者在响应点上可能重叠，使用原则：
- `IBuffTrigger`：处理"某个 Buff 在特定条件下触发的效果"，逻辑归属于 Buff 本身
- `IPassiveAbility`：处理"与角色身份绑定、不依赖任何 Buff 存在的固有能力"
- 同一效果不应同时挂在两处（避免重复触发），接入时需明确归属

---

## 11. Project Adapter Layer

每个接入项目维护自己的适配层，SDK 不包含此层。

```
ProjectAdapterLayer/
├── ProjectBattleBootstrap.cs   ← 组装 BattleConfig
├── ProjectCommandSource.cs     ← 接入项目输入系统（或直接用 Input.UnityInput）
├── ProjectViewBridge.cs        ← 接入项目 View 系统（或直接用 Presentation.ViewBridge）
├── ProjectConfigProvider.cs    ← 接入项目配置系统
└── ProjectNetworkAdapter.cs    ← 接入项目网络 SDK（StateSync 使用）
```

> 使用官方标准模块（Input.UnityInput / Presentation.ViewBridge）的项目，Adapter Layer 可以非常薄，只需要接配置系统和网络层。

---

## 12. Snapshot 设计

### 12.1 结构

```
BattleSnapshot
├── Tick
├── IsDelta / BaselineTick    （Delta Snapshot 在 v2 路线图中展开；当前全量处理）
├── EntitySnapshot[]
│   ├── EntityId / CampId
│   ├── Position / Rotation / Velocity（ECS.Movement 存在时）
│   ├── HP / Shield
│   ├── StateTags / LifeState
│   ├── ActiveSkillId / SkillPhase
│   └── CoreBuffState[]
├── 模块扩展 Sections（Key → blittable 数据块）
│   ← 非实体粒度数据通过具名 Section 写入，Core 不感知具体类型
│   ← 典型内容：ProjectileSnapshot[]（Combat.Projectile）、WorldStateComponent（GameWorld.TriggerSystem）
├── RuleStateSnapshot
└── RandomState               （由 IBattleRandom.ExportState() 写入；ImportSnapshot 时调 ImportState 还原随机序列）
```

### 12.2 零 GC 导出

`ExportSnapshot` 不返回新对象，而是写入调用方持有并跨 Tick 复用的 `BattleSnapshotWriter`，避免状态同步高频路径产生 GC。`BattleSnapshotWriter` 归 `ISyncModule` 持有，在 `OnDispose()` 中释放。

**BattleSnapshotWriter 两级写入路径**：

| 路径 | 适用场景 | 说明 |
|------|---------|------|
| 实体路径 | 每个实体的每帧状态 | 按实体 ID 写入 EntitySnapshotData，批量追加；CoreSnapshotContributor / MovementSnapshotContributor 等使用 |
| 具名 Section 路径 | 全局/非实体粒度数据 | 以字符串 Key 写入任意 blittable 数据块；TriggerSnapshotContributor（WorldStateComponent）/ ProjectileSnapshotContributor（ProjectileSnapshot[]）等使用 |

`BattleSnapshot`（只读视图）包含对应的实体列表和 Section 字典，读取方通过 Key 按需取出扩展数据。

### 12.3 协作式构建（ISnapshotContributor）

各模块在 `OnInstall` 时向 Kernel 注册自己的 `ISnapshotContributor` 实现，`SnapshotBuildSystem` 在 PostSimulationGroup 末尾（BattleEvent 收集后）遍历全部 Contributor 协作构建 Snapshot，Core 不需要知道各模块的具体组件字段。

| Contributor | 来源 | 写入路径 | 写入内容 |
|-------------|------|---------|---------|
| CoreSnapshotContributor | Core（自动注册）| 实体路径 | EntityId / Camp / HP / Shield / LifeState / StateTags |
| RandSnapshotContributor | Core（自动注册）| 具名 Section | RandomState |
| MovementSnapshotContributor | ECS.Movement | 实体路径 | Position / Rotation / Velocity |
| SkillSnapshotContributor | Combat.Skill | 实体路径 | ActiveSkillId / SkillPhase / Cooldowns |
| BuffSnapshotContributor | Combat.Buff | 实体路径 | CoreBuffState[] |
| ProjectileSnapshotContributor | Combat.Projectile | 具名 Section | ProjectileSnapshot[]（非实体粒度，独立于 EntitySnapshot）|
| TriggerSnapshotContributor | GameWorld.TriggerSystem | 具名 Section | WorldStateComponent（全局机关状态）|

`ReadSnapshot`（ImportSnapshot 时调用）由相同 Contributor 负责将对应字段还原到 ECS World。

### 12.4 用途

状态同步广播 / 断线重连 / 预测校正 / 一致性校验 / Snapshot Diff 调试 / Replay 校验

---

## 13. BattleEvent 设计

### 13.1 两套机制的关系

| 机制 | 职责 | 调用时机 |
|------|------|---------|
| `IBattleWorld.DrainEvents(output)` | 仿真结果输出，批量取出本 Tick 产生的所有事件 | 每 Tick `Step()` 完成后，由 ISyncModule 调用 |
| `IBattleEventBus` | 模块间异步通知，ViewBridge / 工具模块订阅后收到分发 | ISyncModule 调 DrainEvents 后逐条 Dispatch |

**每 Tick 执行顺序**：

```
ApplyFrameInputs(tick, commands)
    → Step(tick)
    → DrainEvents(reusedBuffer)
    → IBattleEventBus.DispatchAll(reusedBuffer)
        → ViewBridge.OnEvents(...)
        → Tools.Debugger / HitboxVisualizer / ...
```

**关键规则**：`Step()` 内部不回调任何 EventBus 订阅者，消除"订阅者在 Tick 中调 ApplyCommand 导致递归 Step"的风险。

### 13.2 事件类型

```
SkillStartedEvent / SkillPhaseChangedEvent
ProjectileSpawnedEvent / HitConfirmedEvent
DamageAppliedEvent / HealAppliedEvent
BuffAddedEvent / BuffRemovedEvent
EntityDiedEvent / EntityRespawnedEvent
RoundStartedEvent / RoundEndedEvent / BattleResultEvent
TriggerActivatedEvent / TriggerDeactivatedEvent
```

---

## 14. 数值类型与确定性策略

**已确定使用内置 FixedPoint（`fp` Q31.32），不可逆。**

| 层 | 类型 | 说明 |
|------|---------|------|
| 仿真层（BattleWorld / ECS Systems） | `fp` / `fp2` / `fp3` / `fpquat` | 坐标、速度、属性、伤害值、旋转 |
| BattleCommand Payload | `fp2` / `fp3` | 方向/坐标输入，保证确定性 |
| Snapshot 序列化 | `StructLayout(Sequential)` | 字节布局固定，跨版本兼容 |
| 表现层（ViewBridge / CameraRig） | `float3` | 从 RenderTransformComponent 读取，驱动 Unity Transform |

---

## 15. MVP 开发顺序

### 阶段 1：Core + Sync.Local 跑通

**目标**：BattleWorld + Sync.Local + ECS.Core + ECS.Movement + Combat.Attribute（基础 HP 扣减）+ BattleEvent

**验收**：玩家移动 → 受伤（HP 变化）→ 死亡 → 事件打印

### 阶段 2：Combat 模块 + 输入模块

**目标**：Combat.Attribute + Skill + Buff + Hitbox + Input.UnityInput

**验收**：3 种技能、Buff 叠加过期、键盘/手柄输入正常

### 阶段 3：游戏流程 + 表现

**目标**：GameFlow.SpawnManager + RoundManager + ScoreTracker + Presentation.ViewBridge

**验收**：完整一局：开始 → 战斗 → 结算 → 飘字血条正常

> `Presentation.CameraRig` 为 v1.5 可选，本阶段用项目自有相机逻辑替代。

### 阶段 4：Snapshot（v1 必做）

**目标**：SnapshotBuildSystem + ISnapshotContributor + 仿真确定性验证

**验收**：ExportSnapshot → ImportSnapshot 后仿真状态完全还原，确定性校验通过

> `Tools.Replay`（完整录制回放）为 v1.5 可选，本阶段只需验证 Snapshot 确定性，不要求录像功能。

### 阶段 5：Sync.StateSync（v1.5 可选）

**目标**：StateSyncModule + Loopback 自测 + 断线重连

**验收**：两端 Snapshot 一致性达标

> 此阶段为 v1.5 可选，不阻塞 v1 产品发布。优先在 v1 本地对战稳定后引入。

### 阶段 6：工具链完善

**目标**：Tools.Debugger 基础版（v1 必做）+ HitboxVisualizer + SnapshotDiff（v1.5 可选）

---

### BattleSandbox 示例项目

随 `core 1.0` 一并发布，不属于任何 UPM 包，作为独立 Unity 项目提供。

| 内容 | 说明 |
|------|------|
| Tutorial 关卡 | 逐步引导接入：Core 启动 → 基础移动 → 战斗模块 → Snapshot（v1 路径）；StateSync 章节作为追加模块演示，标注"v1.5" |
| 单机模块组合 | 涵盖 8.1（单机动作）推荐组合，可直接运行（v1 首发随附）|
| 联网模块组合 | 涵盖 8.3（联网竞技）推荐组合（v1.5 随 StateSync 模块一并追加）|
| 自动化回归测试 | 覆盖 Snapshot 一致性、确定性验证、断线重连的端到端测试套件 |
| 全注释代码 | 每个 Adapter 层文件含接入说明，是项目侧 Adapter 的参考实现 |

> `BattleSandbox` 在版本迁移时同步更新，用于验证 core 升级后所有模块回归通过。

> **BattleSandbox 首发范围说明**：BattleSandbox 的覆盖范围与产品功能首发范围（Section 1.3）不完全一致。**SDK 质量保障项**（Snapshot 一致性验证、StateSync Loopback 单机自测）在 BattleSandbox 首发中即覆盖，用于保障 SDK 内部质量基线；**业务功能项**（联网对战、完整 Replay）按 Section 1.3 分阶段由游戏项目按需引入。前者是 SDK 质量门禁，后者是项目功能里程碑，两者独立排期，不应混淆。

#### BattleSandbox 职责边界

BattleSandbox 是持续维护资产，须明确边界以避免无限膨胀：

**必须覆盖（每个 SDK major 版本回归）**

| 验证内容 | 说明 |
|---------|------|
| Tutorial 接入流程 | Core + Sync.Local + ECS.Movement + Combat 基础组合的完整接入演示 |
| Snapshot 一致性 | ExportSnapshot → ImportSnapshot → 确定性回放三段验证 |
| StateSync Loopback | 单机模拟两端通信，验证断线重连和 Snapshot 校正 |
| 版本迁移回归 | core 升级后 Sandbox 全套测试绿通，方可标记版本稳定 |

**不强制覆盖（由各模块包自行维护 Sample）**

- 非标准模块组合（项目自定义 Adapter 多样化，Sandbox 不穷举）
- 复杂角色专属机制（由游戏项目自建 Demo 验证）
- v1.5 可选模块（`combat.projectile`、`gameworld.triggersystem` 等）在对应模块包内维护独立 Sample

**禁止放入 BattleSandbox**

- 完整游戏玩法逻辑（Sandbox 是 SDK 示例，不是游戏原型）
- 项目私有 Adapter 实现（归各游戏项目仓库）
- 性能压测场景（独立 BenchmarkScene 维护，不混入 Tutorial 流程）

### 性能与带宽预算目标（v1）

> 以下为设计目标值，用于在方案评审和验收阶段量化约束，不是实测结果。各项目接入时应依据目标平台实际填写，SDK 按此目标设计结构，不做超出范围的优化。

| 指标 | 目标值 | 说明 |
|------|--------|------|
| 典型对战规模 | 8 人局 | 派对游戏基准；超出需分层裁剪 |
| 仿真频率 | 20 Hz | `TickRate` 默认值 |
| 主线程单 Tick 预算（移动端中端机）| ≤ 2 ms | A15 / SD888 级；超出需优化 Job 并行度 |
| 仿真层最大实体数（移动端）| ≤ 200 | 超出需降频或关闭非核心模块 |
| 全量 Snapshot 目标大小 | ≤ **TBD** KB | 由技术负责人按角色/技能数据量填写 |
| 断线重连 Snapshot 容忍大小 | ≤ **TBD** KB | 弱网首包大小上限，影响重连体验 |
| StateSync 单帧带宽（20Hz 广播）| ≤ **TBD** KB/s | 服务端到单客户端；Delta Snapshot v2 可大幅降低 |
| BattleEvent 峰值吞吐 | ≤ **TBD** 条/Tick | 超出需评估 ViewBridge 处理能力 |

> **TBD 项**：需由技术负责人在首期开发启动前根据目标场景填写，并纳入 BattleSandbox BenchmarkScene 的验收指标。

---

## 16. Package 目录结构

每个模块组是独立的 UPM 包，有自己的 `package.json`、`asmdef`、`Tests/`、`CHANGELOG.md`，可独立版本化迭代。

**包名规则**：`com.company.battle.<group>[.<module>]`

### 16.1 包列表与依赖关系

```
com.company.battle.core
│  ── Abstractions + BattleWorld + BattleKernel + BattleBootstrap
│     + Types (BattleCommand / Snapshot / Event)
│     + ECS/Core（6 个基础 IComponentData）
│     + FixedPoint（fp / fp2 / fp3 / fpmath / fpquat）
│
├── com.company.battle.ecs.movement
│       depends: core
│
├── com.company.battle.sync.local
│       depends: core
│
├── com.company.battle.sync.statesync
│       depends: core, sync.local   ← StateSync 复用 Local 做客户端本地仿真推进
│       optional: ecs.movement      ← 预测偏移（PredictedOffsetComponent）仅在 ECS.Movement 存在时激活
│
├── com.company.battle.combat.attribute
│       depends: core
│
├── com.company.battle.combat.skill
│       depends: core, combat.attribute
│
├── com.company.battle.combat.buff
│       depends: core, combat.attribute
│
├── com.company.battle.combat.projectile
│       depends: core                          ← 可独立引入（弹幕游戏）
│
├── com.company.battle.combat.hitbox
│       depends: core
│       optional: combat.attribute             ← 接入伤害公式时声明
│
├── com.company.battle.input.unityinput
│       depends: core
│
├── com.company.battle.input.ai
│       depends: core
│
├── com.company.battle.gameflow.spawnmanager
│       depends: core
│
├── com.company.battle.gameflow.respawnsystem
│       depends: core, gameflow.spawnmanager
│
├── com.company.battle.gameflow.roundmanager
│       depends: core
│
├── com.company.battle.gameflow.scoretracker
│       depends: core
│
├── com.company.battle.gameworld.triggersystem
│       depends: core
│
├── com.company.battle.presentation.viewbridge
│       depends: core
│
├── com.company.battle.presentation.damagenumbers
│       depends: core, presentation.viewbridge
│
├── com.company.battle.presentation.healthbar
│       depends: core, presentation.viewbridge, ecs.movement
│
├── com.company.battle.presentation.camerarig3d
│       depends: core, ecs.movement
│
├── com.company.battle.presentation.camerarig2d
│       depends: core, ecs.movement
│
├── com.company.battle.presentation.hitfeedback
│       depends: core, presentation.viewbridge
│
├── com.company.battle.tools.debugger
│       depends: core
│
├── com.company.battle.tools.hitboxvisualizer
│       depends: core, combat.hitbox
│
├── com.company.battle.tools.snapshotdiff
│       depends: core
│
└── com.company.battle.tools.replay
        depends: core, sync.local
```

### 16.2 元包（Bundle）

| 元包 | 包含 |
|------|------|
| `com.company.battle.bundles.action3d` | core + ecs.movement + sync.local + combat 全家 + input.unityinput + gameflow.spawnmanager + gameflow.roundmanager + presentation 全家（3D）+ tools.debugger |
| `com.company.battle.bundles.action2d` | 同上，presentation 换 2D 变体 |
| `com.company.battle.bundles.networked` | bundles.action3d + sync.statesync + tools.snapshotdiff |

### 16.3 单包目录结构（以 `combat.skill` 为例）

```
com.company.battle.combat.skill/
├── Runtime/
│   ├── Components/
│   ├── Systems/
│   ├── Abstractions/
│   └── CombatSkillModule.cs
├── Tests/
├── CHANGELOG.md
├── package.json
└── com.company.battle.combat.skill.asmdef
```

---

## 17. 版本策略

### 17.1 多包独立版本化

每个 UPM 包有独立版本号，遵循 semver：

| 变更类型 | 版本号 |
|---------|--------|
| 接口签名 / struct 布局变更（Breaking change）| major |
| 新功能，向后兼容 | minor |
| Bug 修复 | patch |

模块包的 `package.json` 中用精确的 minor 范围声明依赖（如 `"com.company.battle.core": "1.2.x"`），避免自动升级引入 breaking change。

### 17.2 稳定 API（core 包，不做 breaking change）

```
IBattleWorld / ISyncModule / IBattleModule / ICommandSource / IBattleViewBridge
BattleCommand struct 布局（Payload Size=32 固定）
BattleSnapshot Core 固有字段（Tick / IsDelta / BaselineTick / RandomState）
  ← EntitySnapshot 内的模块字段（Position / Velocity / ActiveSkillId 等）随所引入模块版本变化，
     不在稳定 API 范围内；接入方应通过 ISnapshotContributor / BattleSnapshot.GetSection(key) 读写，
     禁止按固定字节偏移直接解析 EntitySnapshot
BattleEvent 基础类型
BattleBootstrap.Build API
BattleKernel.Register / Resolve / AddModule API
fp 类型的字节布局（Q31.32，StructLayout.Sequential）
```

### 17.3 实验性 API（minor 版本可调整）

```
ECS Component 内部字段 / SystemGroup 执行顺序
各模块内部 System 实现
Sync.StateSync Transport 具体实现
工具模块 UI 和格式
```

### 17.4 LTS 计划

`core` 包每个 major 版本维护 **18 个月**安全补丁（patch-only）。模块包跟随 core 的 major 版本维护周期。

### 17.5 主版本迁移指南

`core 1.x → 2.x` 推荐流程：

1. 查阅 core 包 `CHANGELOG.md` "Breaking Changes" 部分，确认影响范围
2. **接口签名变更**：升级 Core 包 → 编译错误 → 逐一修改 Adapter 层
3. **BattleCommand struct 布局变更**：所有模块包需同步升 major 版本
4. **Snapshot 字段变更**：旧录制文件（Replay）不兼容；SDK 提供 `SnapshotMigrationTool` 辅助迁移
5. **fp 字节布局保证稳定**（Q31.32 锁定），不引发数值迁移需求
6. 推荐流程：升级 Staging 环境 → BattleSandbox 完整回归 → 灰度上线

---

## 18. 总结

### 架构核心

```
轻量 Core（接口 + BattleWorld + BattleKernel）
    +
官方标准模块（覆盖通用需求，开箱即用）
    +
项目侧 Adapter（接入自身系统）
```

**关键技术决策**（已锁定，不可逆）：

| 决策 | 选择 | 影响 |
|------|------|------|
| ECS | Unity DOTS Entities 1.x + Burst + Jobs | 高性能，最低 Unity 2022.3 LTS |
| 数值类型 | 内置 `fp`（Q31.32 FixedPoint） | 仿真确定性，为帧同步保留可能 |
| 包结构 | 多 UPM 包（每模块组独立）| 真正按需引入，模块独立版本化 |
| 帧率解耦 | 仿真 20Hz，渲染插值 | 60fps 视觉流畅，仿真确定性不受影响 |
| 线程模型 | 仿真主线程，网络 ConcurrentQueue 桥接 | 无竞态，Burst Jobs 只在 System 内部并行 |

### 官方标准模块全览

| 分类 | 模块 | 说明 |
|------|------|------|
| 同步 | `Sync.Local` | 纯单机本地 |
| 同步 | `Sync.StateSync` | 服务端权威联网 |
| ECS | `ECS.Movement` | 移动相关组件（可选）|
| 战斗 | `Combat.Attribute` | 属性系统 |
| 战斗 | `Combat.Skill` | 技能框架 |
| 战斗 | `Combat.Buff` | Buff 系统 |
| 战斗 | `Combat.Projectile` | 抛射物（可独立）|
| 战斗 | `Combat.Hitbox` | 判定盒（可独立）|
| 输入 | `Input.UnityInput` | Unity Input System 接入 |
| 输入 | `Input.AI` | AI 命令源 |
| 流程 | `GameFlow.SpawnManager` | 实体生成管理 |
| 流程 | `GameFlow.RespawnSystem` | 死亡重生 |
| 流程 | `GameFlow.RoundManager` | 回合状态机 |
| 流程 | `GameFlow.ScoreTracker` | 战斗统计 |
| 世界 | `GameWorld.TriggerSystem` | 机关 / 触发器 / 关卡联动 |
| 表现 | `Presentation.ViewBridge` | 标准表现桥接 |
| 表现 | `Presentation.DamageNumbers` | 飘字 |
| 表现 | `Presentation.HealthBar` | 血条 |
| 表现 | `Presentation.CameraRig.3D` | 透视相机（3D 游戏）|
| 表现 | `Presentation.CameraRig.2D` | 正交相机（2D 游戏）|
| 表现 | `Presentation.HitFeedback` | 受击反馈 |
| 工具 | `Tools.Debugger` | 运行时调试面板 |
| 工具 | `Tools.HitboxVisualizer` | 判定盒可视化 |
| 工具 | `Tools.SnapshotDiff` | 快照对比 |
| 工具 | `Tools.Replay` | 录制 + 回放 |

### 一句话定位

**做一个极度轻量的战斗仿真内核，配套覆盖通用需求的官方标准模块库，让不同类型的游戏项目拿来即用，不重复造轮子。**
