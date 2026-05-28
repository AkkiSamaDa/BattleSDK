# Lua Battle SDK 技术分享

> 一个纯 Lua 实现的确定性战斗仿真框架，支持热更新、独立运行、帧同步。

---

## 一、为什么做这个？

### 问题背景

我们的派对游戏需要一套战斗系统，满足：

1. **帧同步确定性** — 所有客户端相同输入必须产生相同结果
2. **热更新** — 技能/数值/Buff 修改不发版
3. **可复用** — 多个小游戏模式共享同一套战斗底层
4. **低接入成本** — 策划和新同学能快速上手

### 技术选型演变

```
DOTS 版 (Unity ECS + Burst + Jobs)
  → 性能极强，但调试体验差、接入成本高、无法热更新

OOP C# 版 (纯 Class + Dictionary)
  → 降低了接入成本，但仍然无法热更新

Lua 版 ← 最终选择
  → 热更新 + 独立运行 + Lua 5.3 int64 保证确定性
```

**核心决策**：对于 <100 实体的派对游戏，Lua 的性能完全够用（实测 <0.5ms/tick），而热更新的价值远超性能差距。

---

## 二、整体架构

```
┌─────────────────────────────────────────────────────────┐
│                    BattleWorld                           │
│                                                         │
│  ┌─────────────────┐    ┌──────────────────────────┐   │
│  │   EntityStore    │    │    SystemGroups (有序)     │   │
│  │                  │    │                          │   │
│  │  [组件名]        │    │  1. Movement             │   │
│  │    [entityId]    │    │  2. Skill                │   │
│  │      = {data}    │    │  3. Hitbox               │   │
│  │                  │    │  4. Damage               │   │
│  └─────────────────┘    │  5. Buff                  │   │
│                          └──────────────────────────┘   │
│  ┌─────────────────┐    ┌──────────────────────────┐   │
│  │  PendingCommands │    │      EventQueue           │   │
│  │  (外部输入)       │    │  (帧末统一分发)           │   │
│  └─────────────────┘    └──────────────────────────┘   │
└─────────────────────────────────────────────────────────┘
         ▲                              │
         │ applyFrameInputs()           │ drainEvents()
         │                              ▼
┌─────────────────┐           ┌──────────────────┐
│  CommandSource   │           │    EventBus       │
│  (玩家输入/AI)    │           │  (表现层/UI)      │
└─────────────────┘           └──────────────────┘
```

### 设计哲学

| 原则 | 做法 |
|------|------|
| 数据与逻辑分离 | Component 是纯 table（无方法），System 集中处理逻辑 |
| 单向数据流 | System 只往 EventQueue 追加，不直接回调外部 |
| 确定性优先 | 全部数值用定点数（int64），不用浮点 |
| 可测试性 | 无 IO、无随机、无 MonoBehaviour 依赖 |

---

## 三、定点数方案

### 为什么不用浮点？

```
客户端 A (iOS ARM64):  sin(0.1) = 0.09983341664682815...4
客户端 B (Android x86): sin(0.1) = 0.09983341664682815...7
                                                         ↑ 第 17 位不同
→ 10 分钟后位移偏差可能达到整格
```

### Q31.32 定点数

```lua
-- fp 值 = 一个 Lua integer (int64)
-- 高 32 位 = 整数部分，低 32 位 = 小数部分
local SHIFT = 32
local ONE = 1 << 32  -- = 4294967296

-- 1.5 的内部表示 = 1 * ONE + 0.5 * ONE = 6442450944
local speed = fp.fromInt(10)  -- raw: 42949672960

-- 关键：加减直接用整数运算，完全确定
fp.add(a, b)  →  a + b           -- 直接相加
fp.sub(a, b)  →  a - b           -- 直接相减
```

### 乘法：128 位中间值拆分

```lua
function fp.mul(a, b)
    -- 问题：a * b 直接乘会溢出 int64
    -- 解法：拆成 hi/lo 四部分相乘再重组
    local a_hi = a >> 32        -- 高 32 位
    local a_lo = a & 0xFFFFFFFF -- 低 32 位
    local b_hi = b >> 32
    local b_lo = b & 0xFFFFFFFF

    return a_hi * b_hi * ONE    -- 整数×整数 → 左移 32
         + a_hi * b_lo          -- 整数×小数 → 不移
         + a_lo * b_hi          -- 小数×整数 → 不移
         + ((a_lo * b_lo) >> 32)-- 小数×小数 → 右移 32
end
```

```
        a_hi (32b)    a_lo (32b)
    ×   b_hi (32b)    b_lo (32b)
    ─────────────────────────────
        a_lo × b_lo  → 取高 32 位
    a_hi × b_lo      → 不移位
    a_lo × b_hi      → 不移位
    a_hi × b_hi      → 左移 32 位
```

### 为什么 Lua 5.3 能做到？

Lua 5.3 引入了原生 `integer` 类型 = **64 位有符号整数**，不经过 double。运算完全确定：

```lua
-- 验证：同样的运算在任何 Lua 5.3 环境得到相同结果
local a = 42949672960   -- fp(10)
local b = 2147483648    -- fp(0.5)
print(fp.mul(a, b))     -- 永远是 21474836480 = fp(5)
```

---

## 四、ECS 模式在 Lua 中的实现

### Entity = 整数 ID

```lua
local id = store:createEntity()  -- 返回 1, 2, 3, ...
```

### Component = 带名字的 table

```lua
store:addComponent(id, "Transform", {
    position = fp3.new(0, 0, 0),
    prevPosition = fp3.new(0, 0, 0),
})
store:addComponent(id, "Velocity", {
    value = fp3.new(0, 0, 0),
})
```

### System = 有 onUpdate 方法的 table

```lua
local MoveSystem = {}

function MoveSystem:onUpdate(ctx)
    local store = ctx.store
    local dt = ctx.config.tickInterval

    local ids = store:query("Transform")    -- 返回 id 数组快照
    for i = 1, #ids do
        local id = ids[i]
        if store:hasComponent(id, "Velocity") then
            local t = store:getComponent(id, "Transform")
            local v = store:getComponent(id, "Velocity")
            t.prevPosition = {x = t.position.x, y = t.position.y, z = t.position.z}
            t.position = fp3.add(t.position, fp3.mulScalar(v.value, dt))
        end
    end
end
```

### EntityStore 内部结构

```lua
-- 二级 table：components[组件名][entityId] = 数据
self._components = {
    ["Transform"] = {
        [1] = {position = {...}, prevPosition = {...}},
        [3] = {position = {...}, prevPosition = {...}},
    },
    ["Velocity"] = {
        [1] = {value = {...}},
        [3] = {value = {...}},
    },
}
```

`query("Transform")` 返回 `{1, 3}`（快照副本），迭代中可以安全增删组件。

---

## 五、战斗链路：从输入到伤害

```
┌─────────┐     ┌──────────────┐     ┌─────────────┐
│ 玩家按键  │────▶│ MoveCommand   │────▶│ MoveSystem   │
│ type=Move│     │ 设置 Velocity │     │ 更新 Position│
└─────────┘     └──────────────┘     └─────────────┘

┌─────────┐     ┌──────────────┐     ┌─────────────────┐
│ 玩家按键  │────▶│ SkillCast     │────▶│ SkillPhase       │
│type=Skill│     │ phase=Casting │     │ timer 倒计时      │
└─────────┘     └──────────────┘     │ 结束→执行 Effect  │
                                      └────────┬────────┘
                                               │ 创建 Hitbox 实体
                                               ▼
┌──────────────────┐     ┌─────────────────┐     ┌──────────────┐
│ HitboxLifetime    │────▶│ HitDetect        │────▶│ DamageApply   │
│ 清理过期/命中标记  │     │ AABB 碰撞检测     │     │ 扣 HP          │
└──────────────────┘     │ 写入 DamageRequest│     └──────┬───────┘
                          └─────────────────┘            │
                                                         ▼
                                                  ┌──────────────┐
                                                  │ DeathSystem   │
                                                  │ HP≤0 → Dead  │
                                                  └──────────────┘
```

### 技能效果执行器（Strategy 模式）

```lua
-- 默认实现：生成一个 AABB 碰撞体
function DefaultSkillEffectExecutor:execute(ctx, store)
    local id = store:createEntity()
    store:addComponent(id, "Hitbox", {
        ownerId = ctx.casterEntityId,
        center = ctx.casterPosition,
        halfExtents = fp3.new(fp.fromInt(6), fp.fromInt(6), fp.fromInt(6)),
        damage = fp.fromInt(20),
        validTick = ctx.tick,  -- 只存活一帧
    })
end
```

项目接入时可以替换为数据驱动的实现：

```lua
-- 项目自定义：根据技能配置表创建不同形状的碰撞体
function ProjectSkillExecutor:execute(ctx, store)
    local cfg = SkillConfig[ctx.skillId]
    -- 扇形/圆形/矩形/多段... 根据配置决定
end
```

---

## 六、瞬态组件模式

一种巧妙的跨 System 通信方式——不用回调，不用事件，用"写入→消费"：

```lua
-- HitDetectSystem 发现碰撞时：
store:addComponent(targetId, "DamageRequest", {
    attackerId = hb.ownerId,
    rawDamage = hb.damage,
})

-- DamageApplySystem 在同一帧稍后执行时：
local ids = store:query("DamageRequest")
for i = 1, #ids do
    local req = store:getComponent(ids[i], "DamageRequest")
    store:removeComponent(ids[i], "DamageRequest")  -- 消费掉
    -- ... 扣血逻辑
end
```

**好处**：
- System 之间零耦合——HitDetect 不知道 DamageApply 的存在
- 执行顺序由 SystemGroup 注册顺序保证
- 易于调试——任何时候 dump EntityStore 就能看到所有待处理请求

---

## 七、如何扩展新系统

以"中毒 Buff 每秒掉血"为例：

### 1. 定义组件（无需新文件，直接用字符串名）

```lua
store:addComponent(id, "PoisonBuff", {
    damage = fp.fromInt(5),
    interval = fp.fromInt(1),  -- 每 1 秒
    timer = fp.ZERO,
})
```

### 2. 写 System

```lua
local PoisonTickSystem = {}

function PoisonTickSystem:onCreate(ctx)
    self._store = ctx.store
    self._dt = ctx.config.tickInterval
end

function PoisonTickSystem:onUpdate(ctx)
    local store = self._store
    local ids = store:query("PoisonBuff")
    for i = 1, #ids do
        local id = ids[i]
        local poison = store:getComponent(id, "PoisonBuff")
        poison.timer = poison.timer + self._dt
        if poison.timer >= poison.interval then
            poison.timer = poison.timer - poison.interval
            -- 写入伤害请求，DamageApplySystem 会自动处理
            if not store:hasComponent(id, "DamageRequest") then
                store:addComponent(id, "DamageRequest", {
                    attackerId = 0,
                    rawDamage = poison.damage,
                })
            end
        end
    end
end
```

### 3. 注册到 Group

```lua
buffGroup:addSystem(PoisonTickSystem)
-- 放在 BuffTickSystem 之后、DamageApplySystem 之前
```

就这么简单。不需要修改任何已有代码。

---

## 八、Tick 驱动机制

```lua
-- LocalSyncModule 核心逻辑（简化版）
function LocalSyncModule:update(deltaTime)
    self._accumulator = self._accumulator + deltaTime

    while self._accumulator >= self._tickInterval do
        self._accumulator = self._accumulator - self._tickInterval

        -- 1. 收集本帧输入
        local commands = commandSource:dequeue()

        -- 2. 注入 + 推进仿真
        world:applyFrameInputs(tick, commands)
        world:step(tick)

        -- 3. 分发事件给表现层
        local events = world:drainEvents()
        eventBus:dispatchAll(events)

        tick = tick + 1
    end
end
```

**固定步长**：无论渲染帧率多少（30/60/120fps），仿真永远以 `tickRate`（如 20Hz）推进。一帧内可能执行 0~N 个 tick。

---

## 九、目录结构与职责

```
LuaBattle/
├── fp/                   定点数（不可修改，基础设施）
│   ├── fp.lua            Q31.32 运算
│   ├── fp3.lua           三维向量
│   └── fpmath.lua        数学函数
├── core/                 框架核心（不可修改）
│   ├── EntityStore.lua   实体-组件存储
│   ├── SystemGroup.lua   有序 System 容器
│   └── BattleWorld.lua   仿真世界
├── movement/             移动模块（可替换）
├── combat/               战斗模块（可替换/扩展）
│   ├── attribute/        HP/伤害/死亡
│   ├── skill/            技能施法
│   ├── buff/             Buff 管理
│   └── hitbox/           碰撞检测
├── sync/                 驱动层（可替换）
└── tests/                测试
```

---

## 十、性能参考

在 MacBook Pro M1 上用 `lua` 命令行测试（模拟最差环境）：

| 场景 | 实体数 | 每 tick 耗时 |
|------|--------|------------|
| 纯移动 | 100 | ~0.05ms |
| 全链路（skill+hitbox+damage+buff） | 10 | ~0.1ms |
| 全链路 | 50 | ~0.3ms |
| 全链路 | 100 | ~0.6ms |

20 tick/s 的帧预算 = 50ms/tick，实际消耗不到 1%。

---

## 十一、跑通测试

```bash
cd BattleSDK/LuaBattle/tests

# 定点数验证 (28 项)
lua test_fp.lua

# EntityStore 验证 (16 项)
lua test_store.lua

# 全链路冒烟测试 (9 项)
# Movement → Skill → Hitbox → Damage → Death
lua test_smoke.lua
```

---

## 十二、后续规划

1. **Unity 集成 Demo** — 通过 XLua 在 Unity 中运行，配合表现层
2. **网络同步** — Lockstep 输入同步 + 快照校验
3. **配置表驱动** — 技能/Buff 读 Excel 导出的 Lua table
4. **Replay 系统** — 录制输入序列，确定性回放
5. **AI 系统** — 基于 BehaviorTree 的 AI 在 Lua 层实现
