# Battle SDK OOP 版本实施计划

## 一、背景与目标

当前 Battle SDK 基于 Unity DOTS（Entities 1.x + Burst + Jobs）实现。目标产品为面向 Android/iOS 的类似圆梦之星的派对游戏，实体数量有限（<100），团队对 DOTS 接入成本高、调试体验差的反馈明显。

**目标**：创建一套纯 OOP 实现版本，与 DOTS 版本共享抽象层，降低接入门槛和维护复杂度。OOP 版本作为首选开发版本，DOTS 版本保留用于后续性能优化场景。

---

## 二、已确认的设计决策

| 决策项 | 结论 |
|--------|------|
| 共存方式 | 双实现并存，共享 abstractions |
| 共享包 | `com.battle.abstractions` |
| DOTS 包命名 | `com.battle.dots.*` |
| OOP 包命名 | `com.battle.oop.*` |
| 接口清洁化 | 移除 DOTS 类型泄漏 |

---

## 三、包结构总览

```
LocalPackages/
├── com.battle.abstractions/           ← 新建：纯净共享抽象层
├── com.battle.oop.core/               ← 新建：OOP 世界核心
├── com.battle.oop.movement/           ← 新建
├── com.battle.oop.combat.attribute/   ← 新建
├── com.battle.oop.combat.skill/       ← 新建
├── com.battle.oop.combat.buff/        ← 新建
├── com.battle.oop.combat.hitbox/      ← 新建
├── com.battle.dots.core/              ← 重命名自 com.battle.core
├── com.battle.dots.movement/          ← 重命名自 com.battle.ecs.movement
├── com.battle.dots.combat.attribute/  ← 重命名自 com.battle.combat.attribute
├── com.battle.dots.combat.skill/      ← 重命名自 com.battle.combat.skill
├── com.battle.dots.combat.buff/       ← 重命名自 com.battle.combat.buff
├── com.battle.dots.combat.hitbox/     ← 重命名自 com.battle.combat.hitbox
├── com.battle.sync.local/             ← 不改名，双栈共用
├── com.battle.input.unityinput/       ← 不改名，双栈共用
├── com.battle.presentation.viewbridge/← 不改名，双栈共用
└── com.battle.tools.debugger/         ← 不改名，双栈共用
```

依赖关系：
```
com.battle.abstractions (零 DOTS 依赖)
    ↑
    ├── com.battle.oop.core → oop.movement / oop.combat.*
    ├── com.battle.dots.core → dots.movement / dots.combat.*
    └── sync.local / input / viewbridge / debugger（双栈共用）
```

---

## 四、DOTS 设计思想取舍

不是全盘照搬 DOTS，而是逐条对比，只保留 OOP 中确实更好的部分。

### 4.1 数据与逻辑分离 → 部分采纳

**DOTS 做法**：Component 是纯 struct 无任何方法，System 是纯逻辑。这是 Burst/blittable 的硬约束。

**OOP 取舍**：
- **保留**：Component 主要是数据容器，System 集中处理业务逻辑 — 保证可测试性和可替换性
- **放宽**：Component 允许便捷方法（`Reset()`、`Clone()`、计算属性），只要不包含业务逻辑。OOP 的优势就是封装，完全禁止方法是过度约束

```csharp
// ✅ OOP 版：允许便捷方法
public sealed class TransformData {
    public fp3 Position;
    public fp3 PrevPosition;
    public void Reset() { Position = fp3.Zero; PrevPosition = fp3.Zero; }
}

// ❌ 不允许：业务逻辑放在组件里
public sealed class TransformData {
    public void ApplyVelocity(fp3 velocity, fp dt) { Position += velocity * dt; }
}
```

### 4.2 延迟结构变更 (ECB) → 不采纳

**DOTS 做法**：EntityCommandBuffer 延迟执行 Add/Remove，因为 Job 并发 + Archetype 内存布局变更代价大。

**OOP 取舍**：
- **直接操作**：System 内直接调用 `store.AddComponent()` / `store.RemoveComponent()`
- **安全迭代**：`Query<T>()` 返回 `List<int>` 快照副本，迭代中修改 Dictionary 不会崩溃
- **理由**：OOP 主线程单步执行，无并发问题。ECB 增加"什么时候生效"的心智负担，直接操作更直观、更易调试

### 4.3 System 确定性执行顺序 → 采纳

**理由**：确定性仿真是核心需求，与 DOTS/OOP 无关。保持有序 SystemGroup：Movement → Skill → Hitbox → Damage → Buff。

### 4.4 Singleton Entity 配置 → 不采纳

**DOTS 做法**：`SimulationConfigData` 是 Singleton Entity，System 通过 `SystemAPI.GetSingleton` 查询。这是因为 ISystem 是 struct 没有构造函数。

**OOP 取舍**：
- **构造注入**：`OopSystemContext` 在 `OnCreate` 时注入，System 直接读 `ctx.Config.TickInterval`
- **理由**：依赖注入是 OOP 标准做法，比"查询一个只有一行的表"更清晰

### 4.5 事件只追加、帧末分发 → 采纳

**理由**：单向数据流是架构决策，非 DOTS 特有。System 只追加事件到 List，帧末统一 Drain + Dispatch，保证事件处理不干扰仿真逻辑。

### 4.6 Snapshot 贡献者模式 → 采纳

**理由**：模块化序列化是好的架构设计，非 DOTS 特有。每个模块注册自己的 Contributor，通过 IEntityStore 读写。

### 取舍总结

| DOTS 设计思想 | 决策 | OOP 替代方案 |
|-------------|------|-------------|
| 数据与逻辑完全分离 | 部分采纳 | 允许便捷方法，禁止业务逻辑 |
| 延迟结构变更 (ECB) | **不采纳** | 直接操作 + Query 返回快照副本 |
| System 确定性执行顺序 | 采纳 | — |
| Singleton Entity 配置 | **不采纳** | 构造注入 |
| 事件只追加帧末分发 | 采纳 | — |
| Snapshot 贡献者模式 | 采纳 | — |

---

## 五、质量保证规范（每个 Phase 必须执行）

### 单元测试要求

每个 Phase 交付时必须包含对应的 EditMode 单元测试，覆盖：
- **正向路径**：核心功能按预期工作
- **边界条件**：空集合、零实体、重复操作
- **异常路径**：非法参数、未注册组件、已销毁实体
- 测试命名格式：`MethodName_Scenario_ExpectedResult`

### 设计 Review 检查清单

每个 Phase 完成后，代码必须通过以下 Review 项：

| 检查项 | 标准 |
|--------|------|
| 数据与逻辑分离 | Component 可有便捷方法（Reset/Clone），但业务逻辑必须在 System 中 |
| 安全迭代 | Query 返回快照副本，System 可直接操作 EntityStore |
| 执行顺序确定性 | System 注册到正确的 Group，组内顺序与 DOTS 版一致 |
| 接口对齐 | 所有公开 API 与 com.battle.abstractions 中的接口签名一致 |
| 无 DOTS 依赖 | OOP 包的 asmdef 不引用 Unity.Entities / Burst / Collections |
| 命名规范 | 组件用 Data 后缀，System 用 Oop 前缀，Module 用 Oop 前缀 |
| GoF 设计模式 | 工厂方法（Bootstrap）、策略模式（ISkillEffectExecutor）、观察者（EventBus）等正确应用 |
| 无魔法数字 | 常量抽取、配置化 |

---

## 六、DOTS 类型泄漏清理

当前 `com.battle.core/Runtime/Abstractions/` 中 5 个接口依赖 DOTS 类型：

| 接口 | DOTS 类型污染 | 清理方案 |
|------|--------------|---------|
| `IBattleWorld.cs` | `GetEntityManager()` 返回 `EntityManager` | 移除该方法 |
| `IEntityMapper.cs` | `Register/TryGetEntity` 参数为 `Entity` | 整个接口移除（职责并入 IEntityStore） |
| `ISnapshotContributor.cs` | `WriteSnapshot/ReadSnapshot` 参数为 `EntityManager` | 改为 `IEntityStore` |
| `IBattleQuery.cs` | `TryGetEntity(out Entity)` | 移除该方法 |
| `ISkillEffectExecutor.cs` | `Execute` 参数为 `EntityCommandBuffer` | 改为 `IEntityStore`（直接创建实体，无需 CommandBuffer，与 4.2 决策一致） |

**新增抽象接口**：

1. **`IEntityStore`** — 统一实体存储抽象（替代 EntityManager 在接口中的角色，同时承担 IEntityMapper 与 SkillEffectExecutor 所需的实体创建职责）

> 注：原计划新增 `ISkillCommandBuffer`，但根据第四章 4.2 的取舍分析，OOP 主线程串行执行下没有引入 CommandBuffer 的必要。技能特效执行器直接通过 `IEntityStore` 创建 Hitbox 实体即可。

---

## 七、OOP 核心设计

### 5.1 实体容器：`OopEntityStore`

**设计原则**：基于 Dictionary 的分离式存储（非 Archetype）

```csharp
// 核心数据结构
Dictionary<Type, Dictionary<int, object>> _components;
                 ^^^^^^^^        ^^^^^^
                 组件类型        entityId → 组件实例

HashSet<int> _entities;  // 所有存活实体
```

**查询机制**：
```csharp
public IReadOnlyList<int> Query<T>() where T : class, new()
{
    // 返回快照副本（List<int>），而非迭代器
    // 调用方可在迭代中安全地 Add/Remove 组件
    // 对于 <100 实体，直接复制 _components[typeof(T)].Keys
}
```

**无延迟结构变更**：
- System 内直接调用 `store.AddComponent()` / `store.RemoveComponent()`
- 不使用 CommandBuffer（参见第四章 4.2 取舍分析）
- Query 返回快照副本保证迭代安全

### 5.2 System 执行模型

**接口定义**：
```csharp
public interface IOopSystem
{
    void OnCreate(OopSystemContext ctx);
    void OnUpdate(OopSystemContext ctx);
    void OnDestroy();
}

public class OopSystemContext
{
    public IEntityStore Store;              // 直接操作，无需 CommandBuffer
    public OopSimulationConfig Config;      // 构造注入，非 Singleton 查询
    public IReadOnlyList<BattleCommand> FrameCommands;
    public List<BattleEventData> EventQueue;
}
```

**执行顺序**（与 DOTS 对应）：
```
BattleWorldOop.Step(tick):
  1. PreSimulation Systems
  2. Movement Systems
  3. Combat/Skill Systems
  4. Combat/Hitbox Systems
  5. Combat/Damage Systems
  6. Combat/Buff Systems
  7. PostSimulation Systems
  8. DrainEventQueue
```

### 5.3 组件设计

**OOP 组件是 class**（非 struct），命名用 `Data` 后缀：

```csharp
// DOTS 版本
public struct TransformComponent : IComponentData {
    public fp3 Position;
    public fp3 PrevPosition;
}

// OOP 版本
public sealed class TransformData {
    public fp3 Position;
    public fp3 PrevPosition;
}
```

**优势**：
- 引用类型，`GetComponent` 后直接修改字段，无需 `SetComponent`
- 无 blittable 约束
- 可用对象池优化高频瞬态组件（如 HitboxData）

### 5.4 BattleWorldOop 概要

```csharp
public sealed class BattleWorldOop : IBattleWorld
{
    private readonly OopEntityStore _store;
    private readonly OopSimulationConfig _config;
    private readonly List<BattleEventData> _eventQueue;

    // System 组（有序列表，等价 ComponentSystemGroup）
    private readonly OopSystemGroup _preSimGroup;
    private readonly OopSystemGroup _moveGroup;
    private readonly OopSystemGroup _combatSkillGroup;
    private readonly OopSystemGroup _combatHitboxGroup;
    private readonly OopSystemGroup _combatDamageGroup;
    private readonly OopSystemGroup _combatBuffGroup;
    private readonly OopSystemGroup _postSimGroup;
    private readonly OopSystemGroup _renderGroup;

    // IBattleWorld 实现
    public void Step(int tick) { ... }
    public void ApplyFrameInputs(int tick, IReadOnlyList<BattleCommand> commands) { ... }
    public void ImportSnapshot(BattleSnapshot snapshot) { ... }
    public BattleSnapshot ExportSnapshot() { ... }
    public IReadOnlyList<BattleEventData> DrainEvents() { ... }
    public void AddSimulationSystem(Type systemType) { ... }
    public void AddSimulationSystem(Type systemType, Type targetGroup) { ... }
    public void AddRenderSystem(Type systemType) { ... }
    public void UpdateRenderInterpolation(float alpha) { ... }
    // 注意：不再有 GetEntityManager()
}
```

### 5.5 OopBattleBootstrap

等价于 `BattleBootstrap`，但创建 `BattleWorldOop` 替代 `BattleWorldImpl`：

```csharp
public static class OopBattleBootstrap
{
    public static BattleSession Build(BattleConfig config) { ... }

    private static BattleWorldOop RegisterSdkDefaults(BattleKernel kernel, BattleStartContext ctx)
    {
        // 注册 IBattleRandom、IEntityStore、IBattleWorld(OopWorld)、IBattleEventBus
    }
}
```

### 5.6 OOP System 换皮示例

**MoveSystem**：
```csharp
// DOTS 版（41行，含 IJobEntity）
[BurstCompile]
public partial struct MoveSystem : ISystem { ... }

// OOP 版（~20行）
public sealed class OopMoveSystem : IOopSystem
{
    public void OnUpdate(OopSystemContext ctx)
    {
        fp tickInterval = ctx.Config.TickInterval;
        foreach (int id in ctx.Store.Query<TransformData>())
        {
            if (!ctx.Store.HasComponent<VelocityData>(id)) continue;
            var t = ctx.Store.GetComponent<TransformData>(id);
            var v = ctx.Store.GetComponent<VelocityData>(id);
            t.PrevPosition = t.Position;
            t.Position += v.Value * tickInterval;
        }
    }
}
```

**HitDetectSystem**：
```csharp
// OOP 版，业务逻辑（AABB 碰撞公式）完全不变
public sealed class OopHitDetectSystem : IOopSystem
{
    public void OnUpdate(OopSystemContext ctx)
    {
        var hitThisTick = new HashSet<int>();
        foreach (int hbId in ctx.Store.Query<HitboxData>())
        {
            var hb = ctx.Store.GetComponent<HitboxData>(hbId);
            foreach (int targetId in ctx.Store.Query<TransformData>())
            {
                if (targetId == hb.OwnerId) continue;
                var t = ctx.Store.GetComponent<TransformData>(targetId);
                fp3 diff = t.Position - hb.Center;
                bool inside = fpmath.Abs(diff.x) <= hb.HalfExtents.x
                           && fpmath.Abs(diff.y) <= hb.HalfExtents.y
                           && fpmath.Abs(diff.z) <= hb.HalfExtents.z;
                if (!inside || !hitThisTick.Add(targetId)) continue;

                // 写入伤害请求
                ctx.Store.SetComponent(targetId, new DamageRequestData {
                    AttackerId = hb.OwnerId, RawDamage = hb.Damage
                });
                // 发事件
                ctx.EventQueue.Add(new BattleEventData { ... });
            }
        }
    }
}
```

---

## 八、分阶段实施计划

### Phase 1 — 提取 `com.battle.abstractions`（1.5天）

**目标**：从 com.battle.core 中提取所有无 DOTS 依赖的接口和共享类型。

**文件清单**：
```
com.battle.abstractions/Runtime/
├── Abstractions/
│   ├── IBattleModule.cs
│   ├── ISyncModule.cs
│   ├── ICommandSource.cs
│   ├── IBattleEventBus.cs
│   ├── IBattleRandom.cs
│   ├── IBattleViewBridge.cs
│   ├── ITickObserver.cs
│   ├── IBattleWorld.cs          (清洁版，无 GetEntityManager)
│   ├── IBattleQuery.cs          (清洁版，无 TryGetEntity(out Entity))
│   ├── ISnapshotContributor.cs  (参数改为 IEntityStore)
│   ├── ISkillEffectExecutor.cs  (参数改为 IEntityStore)
│   └── IEntityStore.cs          (新增)
├── SharedTypes/
│   ├── BattleCommand.cs
│   ├── BattleEvent.cs
│   ├── BattleSnapshot.cs
│   ├── BattleSnapshotWriter.cs
│   ├── BattleConfig.cs
│   ├── BattleStartContext.cs
│   └── SkillEffectContext.cs
├── Kernel/
│   ├── BattleKernel.cs
│   └── BattleSession.cs         (改为持有 IBattleWorld 接口)
├── FixedPoint/
│   ├── fp.cs / fp2.cs / fp3.cs / fpquat.cs / fpmath.cs
├── package.json
└── com.battle.abstractions.asmdef (无 Unity.Entities 引用)
```

**验收标准**：
- 包编译通过，asmdef 无 Unity.Entities 引用
- 所有原有 DOTS 包可依赖此包编译通过（通过适配器）
- **单元测试**：接口契约测试（IEntityStore 方法签名验证）
- **设计 Review**：确认所有接口无 DOTS 类型泄漏；BattleKernel/BattleSession 与具体实现解耦

### Phase 2 — 创建 `com.battle.oop.core`（3天）

**目标**：实现 OOP 版 IBattleWorld，包含实体存储、System 框架、事件队列。

**文件清单**：
```
com.battle.oop.core/Runtime/
├── EntityStore/
│   └── OopEntityStore.cs
├── Systems/
│   ├── IOopSystem.cs
│   ├── OopSystemContext.cs
│   └── OopSystemGroup.cs
├── World/
│   ├── BattleWorldOop.cs
│   └── OopSimulationConfig.cs
├── Snapshot/
│   ├── OopSnapshotHelper.cs
│   └── OopCoreSnapshotContributor.cs
├── Bootstrap/
│   └── OopBattleBootstrap.cs
├── Query/
│   └── OopBattleQueryImpl.cs
├── Identity/
│   └── EntityIdentityData.cs
├── package.json (依赖 com.battle.abstractions)
└── com.battle.oop.core.asmdef
```

**验收标准**：
- `OopEntityStore` 单元测试通过（Create/Destroy/Add/Remove/Query）
- `BattleWorldOop.Step(0)` 后能 DrainEvents()
- `OopBattleBootstrap.Build()` 返回可工作的 BattleSession
- **单元测试**：OopEntityStore 测试（正向+边界+异常共 ~15 个）、BattleWorldOop 集成测试（~5 个）、Query 快照安全性测试（~3 个）
- **设计 Review**：EntityStore 查询返回快照副本、System 直接操作 Store、SystemGroup 执行顺序确定性、构造注入而非 Singleton 查询

### Phase 3 — OOP Movement + Attribute（2天）

**文件清单**：
```
com.battle.oop.movement/Runtime/
├── Components/
│   ├── TransformData.cs
│   ├── VelocityData.cs
│   ├── RotationData.cs
│   └── RenderTransformData.cs
├── Systems/
│   ├── OopMoveCommandSystem.cs
│   ├── OopMoveSystem.cs
│   └── OopRenderInterpolationSystem.cs
├── OopMovementModule.cs
└── package.json

com.battle.oop.combat.attribute/Runtime/
├── Components/
│   ├── AttributeData.cs
│   ├── LifeStateData.cs
│   └── DamageRequestData.cs
├── Systems/
│   ├── OopDamageApplySystem.cs
│   └── OopDeathSystem.cs
├── OopAttributeModule.cs
└── package.json
```

**验收标准**：
- OopMoveSystem 位移测试通过（等价 W3SmokeTest）
- DamageApply → Death 链路通过
- **单元测试**：OopMoveSystem 测试（~5 个）、OopMoveCommandSystem 测试（~3 个）、OopDamageApplySystem 测试（~5 个）、OopDeathSystem 测试（~3 个）、Snapshot 往返测试（~4 个）
- **设计 Review**：组件类无行为方法、System 无跨帧状态、System 注册到正确 Group、与 DOTS 版业务逻辑一致

### Phase 4 — OOP Skill + Buff + Hitbox（3天）

**文件清单**：
```
com.battle.oop.combat.skill/Runtime/
├── Components/
│   ├── SkillStateData.cs
│   └── CooldownListData.cs (List 替代 DynamicBuffer)
├── Systems/
│   ├── OopSkillCastSystem.cs
│   ├── OopSkillPhaseSystem.cs
│   └── OopCooldownSystem.cs
├── OopDefaultSkillEffectExecutor.cs
├── OopSkillModule.cs
└── package.json

com.battle.oop.combat.buff/Runtime/
├── Components/
│   ├── BuffSlotListData.cs (List 替代 DynamicBuffer)
│   └── BuffApplyRequestData.cs
├── Systems/
│   ├── OopBuffApplySystem.cs
│   ├── OopBuffTickSystem.cs
│   └── OopBuffTriggerSystem.cs
├── OopBuffModule.cs
└── package.json

com.battle.oop.combat.hitbox/Runtime/
├── Components/
│   ├── HitboxData.cs
│   └── HitboxHitResultData.cs
├── Systems/
│   ├── OopHitboxLifetimeSystem.cs
│   └── OopHitDetectSystem.cs
├── OopHitboxModule.cs
└── package.json
```

**验收标准**：
- Skill→Hitbox→Damage→Buff 完整链路测试通过（等价 W4SmokeTest）
- **单元测试**：OopSkillCastSystem 测试（~5 个）、OopSkillPhaseSystem 测试（~5 个）、OopCooldownSystem 测试（~3 个）、OopBuffApplySystem 测试（~5 个）、OopBuffTickSystem 测试（~3 个）、OopHitDetectSystem 测试（~5 个）、OopHitboxLifetimeSystem 测试（~3 个）、Skill→Hitbox→Damage→Buff 链路集成测试（~3 个）
- **设计 Review**：DynamicBuffer 替代方案（List）正确性、IEntityStore 直接操作规范、瞬态组件生命周期管理

### Phase 5 — DOTS 包重命名 + 接口适配（1.5天）

**重命名映射**：
| 旧名 | 新名 |
|------|------|
| com.battle.core | com.battle.dots.core |
| com.battle.ecs.movement | com.battle.dots.movement |
| com.battle.combat.attribute | com.battle.dots.combat.attribute |
| com.battle.combat.skill | com.battle.dots.combat.skill |
| com.battle.combat.buff | com.battle.dots.combat.buff |
| com.battle.combat.hitbox | com.battle.dots.combat.hitbox |

**操作**：
1. 修改目录名 + package.json name + asmdef name
2. 更新所有包间依赖引用
3. 更新 manifest.json 路径
4. 在 dots.core 中创建 `EntityManagerEntityStoreAdapter`（包装 EntityManager 实现 IEntityStore）
5. DOTS 版 ISnapshotContributor 适配新签名

**验收标准**：
- 所有现有 DOTS 测试在新包名下全部通过
- Unity 编译无报错
- **单元测试**：EntityManagerEntityStoreAdapter 测试（~5 个）、DOTS SnapshotContributor 新签名适配测试（~3 个）
- **设计 Review**：包间依赖关系图正确、manifest.json 路径无遗漏、适配器模式（Adapter Pattern）正确应用

### Phase 6 — 共用模块兼容 + 测试（2天）

**任务**：
1. `com.battle.sync.local`：`BattleQueryImpl` 拆为 DOTS/OOP 两版，通过 Kernel 解析
2. `com.battle.presentation.viewbridge`：验证与 OOP 兼容
3. 编写 OOP 全链路冒烟测试
4. 编写双栈确定性比较测试（相同输入 → 相同快照）

**验收标准**：
- LocalSyncModule 在 OOP 模式下正常驱动 tick
- 双栈 10tick 快照一致性测试通过
- **单元测试**：OopBattleQueryImpl 测试（~5 个）、LocalSyncModule 集成测试（~3 个）、双栈确定性比较测试（~3 个）、OOP 全链路冒烟测试（~5 个）
- **设计 Review**：全链路从 Bootstrap → Session → SyncModule → World → System → Event → Query 的调用链完整性审查；与设计文档 v3 的架构分层对齐验证

---

## 九、工时估算

| 阶段 | 内容 | 工时 |
|------|------|------|
| Phase 1 | 提取 com.battle.abstractions | 1.5天 |
| Phase 2 | com.battle.oop.core 核心框架 | 3天 |
| Phase 3 | OOP Movement + Attribute | 2天 |
| Phase 4 | OOP Skill + Buff + Hitbox | 3天 |
| Phase 5 | DOTS 包重命名 + 接口适配 | 1.5天 |
| Phase 6 | 共用模块兼容 + 测试 | 2天 |
| **总计** | | **13天** |

---

## 十、关键风险与缓解

| 风险 | 影响 | 缓解 |
|------|------|------|
| ISnapshotContributor 签名变更 | 影响所有 DOTS Contributor | DOTS 侧用 EntityManagerEntityStoreAdapter 包装 |
| BattleSession 硬耦合 BattleWorldImpl | OOP 无法复用 Session | Session 改为持有 IBattleWorld 接口 |
| OOP 组件是 class 产生 GC 压力 | Hitbox 等瞬态实体 | 预留对象池入口，按需启用 |
| 查询性能 | Query<T>() 每次遍历 Dictionary | <100 实体完全可接受，预留 cache 入口 |

---

## 十一、复用分析

| 类别 | 文件数 | 占比 | 说明 |
|------|--------|------|------|
| 完全不改 | ~30 | 30% | 接口 + 类型 + fp + 模块壳 + input + debugger |
| 机械换皮 | ~25 | 60% | Component 去 IComponentData，System 去 ISystem/Burst |
| 真正重写 | ~3 | 10% | BattleWorldOop + OopEntityStore + Query 机制 |
```
