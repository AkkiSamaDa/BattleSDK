# Battle SDK v1 落地实现计划

## Context

基于已通过评审的架构文档 `/Users/czh/Downloads/unity_battle_sdk_design_v3.md`，在新建 Unity 工程中实现 Battle SDK v1 核心路径。
- **Unity**：2022.3.62f1 + **Entities**：1.4.5
- **包名前缀**：`com.battle.*`
- **fp 库**：Fix64（asik/FixedMath.Net，Q31.32）；在 `com.battle.core` 内封装为 `fp / fp2 / fp3 / fpquat / fpmath`，外部模块只见封装类型，不直接依赖 Fix64 API
- **实现形式**：先出实现计划，逐阶段写代码
- **目标范围**：Section 1.4 v1 最小实现粒度，覆盖本地对战闭环

---

## 一、Unity 工程初始化

### 1.1 工程目录结构

```
BattleSDK/                              ← Unity 项目根目录
├── Assets/
│   └── BattleSandbox/                  ← 沙盒场景（示例 + 手动测试）
│       ├── Scenes/
│       │   └── SandboxScene.unity
│       └── Scripts/
│           ├── SandboxBootstrap.cs     ← MonoBehaviour 接入入口
│           └── SandboxViewBridge.cs    ← 最简 OnGUI 表现桥接
├── Packages/
│   └── manifest.json
└── LocalPackages/                      ← SDK 各模块（本地 UPM 包）
    ├── com.battle.core/
    ├── com.battle.sync.local/
    ├── com.battle.ecs.movement/
    ├── com.battle.combat.attribute/
    ├── com.battle.combat.skill/
    ├── com.battle.combat.buff/
    ├── com.battle.combat.hitbox/
    ├── com.battle.input.unityinput/
    ├── com.battle.presentation.viewbridge/
    └── com.battle.tools.debugger/
```

### 1.2 manifest.json 依赖

```json
{
  "dependencies": {
    "com.unity.entities": "1.4.5",
    "com.unity.burst": "1.8.18",
    "com.unity.mathematics": "1.3.2",
    "com.unity.collections": "2.5.1",
    "com.battle.core": "file:../../LocalPackages/com.battle.core",
    "com.battle.sync.local": "file:../../LocalPackages/com.battle.sync.local"
    // ... 其余包随阶段推进添加
  }
}
```

### 1.3 LocalPackage 统一目录结构

```
com.battle.XXX/
├── package.json
├── CHANGELOG.md
├── Runtime/
│   ├── Abstractions/       ← 接口（纯定义，无实现）
│   ├── Components/         ← ECS IComponentData / IBufferElementData
│   ├── Systems/            ← ISystem（[BurstCompile]）
│   └── <实现文件>
├── Tests/
│   └── EditMode/
└── com.battle.XXX.asmdef
```

---

## 二、分阶段实现计划

### 阶段 1：Core + Sync.Local（W1–W2）

**目标**：BattleKernel + BattleBootstrap + BattleSession + Sync.Local 跑通，能驱动一次 Tick 并产出 BattleEvent

#### `com.battle.core` 文件清单

**FixedPoint/**（封装层，外部模块只依赖此层，不直接引用 Fix64）
```
fp.cs       ← struct，封装 Fix64.F64；重载 + - * / < > == 等运算符
fp2.cs      ← fp x, y；Dot / Length / Normalize / Lerp
fp3.cs      ← fp x, y, z；Cross / Dot / Length / Normalize / Lerp
fpquat.cs   ← fp x,y,z,w；Euler / AxisAngle / LookRotation / Slerp / Normalize / Mul / operator*
fpmath.cs   ← static；Sqrt / Sin / Cos / Atan2 / Clamp / Abs / Min / Max 等（均转 Fix64 实现）
```
> Fix64 通过 UPM 或直接拷贝 .cs 文件放入 core 包的 `ThirdParty/Fix64/` 目录；`[BurstCompile]` 代码不能持有托管引用，fp struct 保持 blittable（内部只有 long 字段）。

**Abstractions/**（接口层，全部只含接口定义）
```
IBattleModule.cs        ← OnInstall/OnInitialize/OnStart/OnStop/OnDispose
ISyncModule.cs          ← Update(float deltaTime)；每个 Session 有且仅有一个
IBattleWorld.cs         ← Step(int tick) / ApplyFrameInputs / ImportSnapshot / DrainEvents / ExportSnapshot
IBattleRandom.cs        ← Initialize(ulong seed) / NextInt / NextFp / ExportState / ImportState
IBattleQuery.cs         ← CurrentTick / TryGetEntity / GetAllEntities(List) / GetBuffs / GetSkills
IBattleViewBridge.cs    ← OnBattleEvents(List<BattleEvent>) / OnTick(IBattleQuery)
IEntityMapper.cs        ← Register / Unregister / TryGetEntity（只在主线程 Structural Change SP 调用）
IBattleEventBus.cs      ← Subscribe<T> / DispatchAll(List<BattleEventData>)
ISnapshotContributor.cs ← WriteSnapshot(EntityManager, BattleSnapshotWriter) / ReadSnapshot(BattleSnapshot, EntityManager)
ITickObserver.cs        ← OnAfterTick(int tick, IBattleQuery query)
ICommandSource.cs       ← Dequeue(List<BattleCommand> output)（output-buffer 模式）
```

**Runtime/**（实现层）
```
BattleKernel.cs         ← Register<T>/RegisterIfAbsent<T>/AddModule/Resolve<T>/ResolveAll<T>
                           Kernel 治理规则注释（Section 5）
BattleConfig.cs         ← SessionId / KernelConfigurator(Action<BattleKernel>) / StartContext / InjectWorld
BattleStartContext.cs   ← MapId / TickRate / Players(PlayerEntry[]) / RandomSeed / Extra
PlayerEntry.cs          ← EntityId / CampId / CharacterId / IsAI / IsLocalPlayer
BattleSession.cs        ← Start() / Update(deltaTime) / Dispose()（逆序 OnDispose）
BattleBootstrap.cs      ← Build(config): Phase 0→4；Build 失败时抛异常（快速失败）
BattleCommand.cs        ← EntityId / Tick / Type(enum) / Payload(32bytes union, fp2/fp3 字段)
BattleEventData.cs      ← blittable struct；EventType / SourceId / TargetId / Flags / Data0~2(long) / ChainDepth
BattleEvent.cs          ← rich struct（可含 string 调试信息，仅主线程使用）
BattleSnapshot.cs       ← Tick / IsDelta / BaselineTick / RandomState / EntitySnapshot[] / Sections(Dict<string,byte[]>)
EntitySnapshot.cs       ← EntityId / CampId / HP / Shield / LifeState / StateTags（Core 固有字段）
BattleSnapshotWriter.cs ← 实体路径（按 EntityId 写 EntitySnapshotData）+ 具名 Section 路径（Key→blittable block）
EntityRegistry.cs       ← IEntityMapper 实现；NativeHashMap<int,Entity>，含线程安全约束注释
BattleRandomImpl.cs     ← IBattleRandom XorShift64 实现；RegisterIfAbsent 注册
BattleWorldImpl.cs      ← IBattleWorld 实现；持有 DOTS World + BattleWorldGroup

Systems/
  BattleWorldGroup.cs         ← [DisableAutoCreation] ComponentSystemGroup；由 BattleWorldImpl.Step() 手动 Update
  PostSimulationGroup.cs      ← BattleEvent 收集后执行；[UpdateInGroup(BattleWorldGroup)]
  SnapshotBuildSystem.cs      ← PostSimulationGroup 末尾；ResolveAll<ISnapshotContributor> 逐一调 WriteSnapshot
  RenderInterpolationGroup.cs ← [DisableAutoCreation]；由 BattleSession.Update() 每渲染帧手动 Update（独立于 BattleWorldGroup）
  CoreSnapshotContributor.cs  ← EntityId/CampId/HP/Shield/LifeState/StateTags 写入 EntitySnapshot
  RandSnapshotContributor.cs  ← RandomState = IBattleRandom.ExportState()
```

#### `com.battle.sync.local` 文件清单

```
Runtime/
  LocalSyncModule.cs    ← ISyncModule 实现
                           Update(dt): 累积 dt，满 1/TickRate 秒时：
                             ICommandSource.Dequeue → ApplyFrameInputs(tick, cmds)
                             → BattleWorld.Step(tick) → DrainEvents → IBattleEventBus.DispatchAll
                             → ITickObserver.OnAfterTick → tick++
```

**阶段 1 验收**
- [ ] `BattleBootstrap.Build(config)` 不抛异常（注入空 Kernel + 空 StartContext）
- [ ] `BattleSession.Start()` → `Update(0.05f)` 触发 ≥1 次 Step
- [ ] `Dispose()` 后 Unity Console 无 NativeContainer 泄露警告

---

### 阶段 2：ECS.Movement + Combat 基础四件套（W3–W4）

**目标**：实体移动 + 技能施放 + Buff + 命中死亡全链路跑通

#### `com.battle.ecs.movement`

```
Components/
  TransformComponent.cs         ← fp3 Position + fp3 PrevPosition（供插值用）
  RotationComponent.cs          ← fpquat（确定性旋转）
  VelocityComponent.cs          ← fp3
  RenderTransformComponent.cs   ← float3（表现层，ViewBridge 只读）
  PredictedOffsetComponent.cs   ← float3（v1 为零值占位；StateSync v1.5 写入）

Systems/
  MoveSystem.cs                 ← [BurstCompile][UpdateInGroup(BattleWorldGroup)] IJobEntity
                                   PrevPosition = Position; Position += Velocity * fp(1)/TickRate
  RenderInterpolationSystem.cs  ← [UpdateInGroup(RenderInterpolationGroup)] 每渲染帧
                                   float3 Lerp(PrevPos, Pos, alpha) + PredictedOffset → RenderTransformComponent

MovementSnapshotContributor.cs  ← Position/Rotation/Velocity 写入 EntitySnapshot
```

#### `com.battle.combat.attribute`

```
Components/
  AttributeComponent.cs         ← MaxHP(fp) / HP(fp) / Shield(fp) / BaseAtk / BaseDef
  LifeStateComponent.cs         ← enum Alive/Dead/Respawning（byte）
  StatTagsComponent.cs          ← uint bitmask（Invincible/Stunned/Silenced/...)
  DamageRequestComponent.cs     ← AttackerId / RawDamage(fp) / DamageType（ECB 写入，消费后销毁）

Systems/
  DamageApplySystem.cs          ← 消费 DamageRequestComponent → 查 IRuleOverride → 扣 HP
                                   → 写 DamageAppliedEvent(BattleEventData) 到 NativeQueue
  DeathSystem.cs                ← HP ≤ 0 && Alive → LifeState = Dead → EntityDiedEvent
```

#### `com.battle.combat.skill`

```
Components/
  SkillStateComponent.cs        ← ActiveSkillId(int) / Phase(enum) / PhaseTimer(fp)
  CooldownBufferElement.cs      ← DynamicBuffer; SkillId / Remaining(fp ticks)

Systems/
  SkillCastSystem.cs            ← 消费 SkillCastCommand → 校验 CD 和 State → Phase = Casting → SkillStartedEvent
  SkillPhaseSystem.cs           ← Casting 倒计时 → 到期调 ISkillEffectExecutor → Phase = Cooldown
  CooldownSystem.cs             ← 每 Tick 递减 DynamicBuffer 中所有 Remaining

SkillSnapshotContributor.cs     ← ActiveSkillId/SkillPhase/Cooldowns 写入 EntitySnapshot
```

#### `com.battle.combat.buff`

```
Components/
  BuffSlotElement.cs            ← IBufferElementData; BuffId(int) / StackCount(byte) / RemainingTicks(int)
  BuffApplyRequestComponent.cs  ← BuffId / TargetEntityId / Stacks（ECB 写入）

Systems/
  BuffApplySystem.cs            ← 消费 BuffApplyRequestComponent → 写/叠加 BuffSlot → BuffAddedEvent
  BuffTickSystem.cs             ← RemainingTicks-- / ≤0 → 清槽 → BuffRemovedEvent
  BuffTriggerSystem.cs          ← 遍历 IBuffTrigger（OnBuffApplied / OnDamageTaken 等时机）

BuffSnapshotContributor.cs      ← BuffSlot[] 写入 EntitySnapshot
```

#### `com.battle.combat.hitbox`

```
Components/
  HitboxComponent.cs            ← OwnerId(int) / fp3 Center / fp3 HalfExtents / ValidTick(int)
  HitboxHitResultTag.cs         ← tag component，HitDetect 命中后 ECB 添加到目标

Systems/
  HitboxLifetimeSystem.cs       ← ValidTick < CurrentTick → ECB.DestroyEntity
  HitDetectSystem.cs            ← [BurstCompile] IJobEntity 两层遍历 AABB 检测
                                   → ECB.ParallelWriter.AddComponent<DamageRequestComponent>(target, ...)
  EndCombatECBSystem.cs         ← [UpdateInGroup(CombatGroup)] 末尾；ECB.Playback()
```

**阶段 2 验收**
- [ ] 发送 MoveCommand → TransformComponent.Position 变化
- [ ] SkillCastCommand → SkillStartedEvent → HitConfirmedEvent → DamageAppliedEvent（DrainEvents 取到）
- [ ] HP ≤ 0 → EntityDiedEvent
- [ ] Buff 添加 → Tick 计时 → 到期 BuffRemovedEvent

---

### 阶段 3：Input + Presentation + Sandbox 场景（W5）

**目标**：可手动操作一局完整战斗，表现层正常

#### `com.battle.input.unityinput`

```
Runtime/
  UnityInputModule.cs       ← IBattleModule；每帧 MonoBehaviour.Update 轮询 Input API
                               → 构造 BattleCommand(Move/Jump/SkillCast) → UnityCommandSource.Enqueue
  UnityCommandSource.cs     ← ICommandSource 实现；主线程写 / LocalSyncModule 主线程读（不需要 ConcurrentQueue）
```

#### `com.battle.presentation.viewbridge`

```
Runtime/
  ViewBridgeModule.cs       ← IBattleModule；OnInstall 时 Register<IBattleViewBridge>(impl)
  ViewBridgeImpl.cs         ← IBattleViewBridge 实现
                               OnBattleEvents: 遍历 List<BattleEvent>，逐条派发 UnityEvent
                               OnTick(query): 调 query.GetAllEntities(buffer)，更新 View 数据
```

#### `BattleSandbox/Scripts/`

```
SandboxBootstrap.cs         ← MonoBehaviour Start() 调 BattleBootstrap.Build
                               注册 UnityInput + ViewBridge + 所有 Combat 模块
SandboxViewBridge.cs        ← MonoBehaviour；订阅 ViewBridgeImpl 事件
                               OnGUI 显示 HP 列表 + 最近 5 条 BattleEvent
```

**阶段 3 验收**
- [ ] WASD → 实体移动，RenderTransformComponent 驱动 GameObject.transform
- [ ] 按键技能 → 血条数字变化
- [ ] 一方死亡 → Console 打印 EntityDiedEvent，OnGUI 标记"Dead"

---

### 阶段 4：Snapshot + 确定性验证（W6）

**目标**：ExportSnapshot → ImportSnapshot 完全还原，确定性回归测试绿通

**补全实现（阶段 1 占位文件此时填充）**
```
SnapshotBuildSystem.cs      ← 实现 ResolveAll<ISnapshotContributor> 遍历调用
BattleSnapshotWriter.cs     ← 实现两级写入路径（实体路径 / 具名 Section 路径）
```

**测试文件**
```
Tests/EditMode/
  SnapshotDeterminismTest.cs  ← 构造 BattleSession → 运行 N Tick
                                 ExportSnapshot → ImportSnapshot
                                 → 再运行 N Tick → 两路 BattleEventData 逐条 Assert.AreEqual
```

**阶段 4 验收**
- [ ] SnapshotDeterminismTest（Test Runner EditMode）绿通
- [ ] RandomState 在 ImportSnapshot 后随机序列一致
- [ ] Snapshot 结构包含所有注册 Contributor 的数据

---

### 阶段 5：Sync.StateSync（v1.5，本计划预留，不实现）

> 待 v1 阶段 1–4 验收稳定后独立排期。

---

### 阶段 6：Tools.Debugger 基础版（W7）

**目标**：Tick 日志 + BattleEvent 打印 + ImGui 面板

#### `com.battle.tools.debugger`

```
Runtime/
  DebuggerModule.cs       ← IBattleModule；OnInstall 订阅 IBattleEventBus
  DebugLogSink.cs         ← ITickObserver；OnAfterTick 打印 "Tick N: X events"
  BattleDebugPanel.cs     ← IMGUI OnGUI；显示 CurrentTick / 实体数 / HP 列表 / 最近事件
```

**阶段 6 验收**
- [ ] Game 视图 ImGui 面板实时显示 Tick 和实体 HP
- [ ] Console 中每 Tick 的 BattleEvent 归组打印

---

## 三、全局实现约束（所有阶段通用）

| 约束 | 说明 |
|------|------|
| 仿真数值全用 fp/fp2/fp3/fpquat | 禁止仿真路径出现 float 计算 |
| 禁止 UnityEngine.Random | 随机数走 IBattleRandom |
| ISystem + [BurstCompile] | 非 Burst 路径必须注明原因 |
| NativeContainer 生命周期 | OnCreate 分配，OnDestroy/OnDispose 释放；Dispose 逆序 |
| IEntityMapper 调用时机 | 只在 Structural Change 安全点（ECB Playback 后）调用，禁止在 Job 内 |
| HitDetect ECB ParallelWriter | Job 内禁止直接 Structural Change，走 ECB.ParallelWriter |
| Step() 不回调 EventBus | EventBus.DispatchAll 在 DrainEvents 后由 SyncModule 触发 |
| RegisterIfAbsent 限 SDK 内部 | 项目代码一律用 Register<T>（快速失败） |
| ICharacterMechanicExtension | 高权限扩展点，每次使用需 code review 审查 |

---

## 四、周度里程碑

| 周 | 目标 | 完成标志 |
|----|------|---------|
| W1 | 工程搭建 + core Abstractions 全部接口定义 | 编译通过（接口只声明不实现）|
| W2 | BattleKernel / BattleBootstrap / BattleSession / Sync.Local 实现 | 阶段 1 验收通过 |
| W3 | ECS.Movement + Combat.Attribute | 实体移动 + 受伤死亡跑通 |
| W4 | Combat.Skill + Combat.Buff + Combat.Hitbox | 技能→命中→Buff 链完整 |
| W5 | Input + ViewBridge + Sandbox 场景 | 可手动操作一局 |
| W6 | Snapshot + 确定性测试 | SnapshotDeterminismTest 绿通 |
| W7 | Tools.Debugger + 整体回归 | Console / ImGui 正常，无 NativeContainer 泄露 |

---

## 五、验证方式

1. **编译验证**：每个 `asmdef` 依赖正确，无循环引用，无 CS 报错
2. **Play Mode 冒烟**：SandboxScene 运行无报错，BattleEvent 有输出
3. **泄露检测**：`Jobs > Leak Detection > Full Stack Traces`，Dispose 后 Console 干净
4. **确定性回归**：EditMode Test Runner 运行 SnapshotDeterminismTest
5. **约束 Checklist**：每阶段完成后过一遍"三、全局实现约束"
