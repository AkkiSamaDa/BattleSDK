# Lua Battle SDK

纯 Lua 实现的确定性战斗仿真框架，等价于 C# OOP 版本（`com.battle.oop.*`）的 Lua 移植。

## 定位

- **热更新**：战斗逻辑全在 Lua 侧，技能/数值/Buff 修改无需发版
- **独立运行**：不依赖 Unity，可用于服务器校验、客户端预测、自动化测试
- **确定性**：基于 Q31.32 定点数，相同输入在任何 Lua 5.3 环境产生相同结果

## 运行环境

- **最低要求**：Lua 5.3（需要原生 64 位整数支持）
- **目标宿主**：hwgamemain 项目中的 XLua v2.1.15（Lua 5.3.5）
- **独立测试**：`lua tests/test_smoke.lua`（任何 Lua 5.3 解释器）

## 架构概览

```
┌─────────────────────────────────────────────────────────┐
│                    BattleSession                         │
│  ┌─────────────┐  ┌────────────────────────────────┐   │
│  │LocalSyncModule│  │         BattleWorld             │   │
│  │(tick 驱动)    │──▶│  ┌──────────────────────────┐ │   │
│  └─────────────┘  │  │      EntityStore          │ │   │
│                    │  │  (Dict<name, Dict<id, T>>) │ │   │
│                    │  └──────────────────────────┘ │   │
│                    │  ┌──────────────────────────┐ │   │
│                    │  │    SystemGroups (有序)     │ │   │
│                    │  │  Movement → Skill → Hitbox│ │   │
│                    │  │  → Damage → Buff          │ │   │
│                    │  └──────────────────────────┘ │   │
│                    │  ┌──────────────────────────┐ │   │
│                    │  │      EventQueue           │ │   │
│                    │  └──────────────────────────┘ │   │
│                    └────────────────────────────────┘   │
└─────────────────────────────────────────────────────────┘
```

## 核心设计思想

### 1. ECS-like 但面向对象

采用"数据与逻辑分离"的 Entity-Component-System 模式，但用 Lua table 代替 struct/class：

- **Entity**：一个整数 ID
- **Component**：一个 Lua table（如 `{position={x=0,y=0,z=0}, prevPosition={...}}`）
- **System**：一个包含 `onUpdate(ctx)` 方法的 table

### 2. 确定性定点数

所有仿真数值使用 Q31.32 定点数（Lua integer = int64），不使用浮点：

```lua
local fp = require("fp.fp")
local speed = fp.fromInt(10)       -- 10.0 → raw: 42949672960
local half = fp.HALF               -- 0.5 → raw: 2147483648
local result = fp.mul(speed, half) -- 5.0
```

### 3. 事件驱动

System 不直接回调外部代码，只往 `ctx.eventQueue` 追加事件。帧末由 Sync 模块统一 drain + dispatch。

### 4. 命令输入

外部输入通过 `BattleCommand` table 注入，格式：
```lua
{
    type = 1,           -- 1=Move, 2=SkillCast
    entityId = 1,       -- 目标实体的逻辑 ID
    directionX = fp.ONE,-- Move 方向 X（定点数）
    directionY = fp.ZERO,
    skillId = 0,        -- SkillCast 时的技能 ID
}
```

## 目录结构

```
LuaBattle/
├── fp/                     定点数数学库
│   ├── fp.lua              Q31.32 核心运算（int64 裸值，无 table 包装）
│   ├── fp2.lua             二维向量 {x, y}
│   ├── fp3.lua             三维向量 {x, y, z}
│   └── fpmath.lua          Abs / Min / Max / Sqrt / Clamp / Lerp
├── core/                   框架核心
│   ├── EntityStore.lua     实体-组件存储（Dict<string, Dict<int, table>>）
│   ├── SystemGroup.lua     有序 System 容器
│   ├── BattleWorld.lua     仿真世界（持有 Store + Groups + Events）
│   ├── BattleKernel.lua    IoC 服务容器
│   └── BattleSession.lua   Session 生命周期管理
├── movement/               移动模块
│   ├── MoveCommandSystem.lua   处理 Move 命令 → 设置 Velocity
│   └── MoveSystem.lua          应用 Velocity → 更新 Position
├── combat/                 战斗模块
│   ├── attribute/          属性 & 伤害
│   │   ├── DamageApplySystem.lua   消费 DamageRequest → 扣 HP
│   │   └── DeathSystem.lua         HP ≤ 0 → 标记 Dead
│   ├── skill/              技能
│   │   ├── SkillCastSystem.lua     处理施法命令
│   │   ├── SkillPhaseSystem.lua    施法倒计时 → 触发效果
│   │   ├── CooldownSystem.lua      冷却计时器递减
│   │   └── DefaultSkillEffectExecutor.lua  默认效果：生成 Hitbox
│   ├── buff/               Buff
│   │   ├── BuffApplySystem.lua     处理 Buff 施加请求
│   │   └── BuffTickSystem.lua      Buff 持续时间递减
│   └── hitbox/             碰撞检测
│       ├── HitDetectSystem.lua     AABB 碰撞 → 写入 DamageRequest
│       └── HitboxLifetimeSystem.lua 过期 Hitbox 清除
├── sync/
│   └── LocalSyncModule.lua 本地 tick 驱动（累积时间 → Step）
└── tests/                  单元测试 & 冒烟测试
    ├── test_fp.lua         定点数运算验证
    ├── test_store.lua      EntityStore CRUD 验证
    └── test_smoke.lua      全链路冒烟测试
```

## 使用示例

### 最简单的启动

```lua
local fp = require("fp.fp")
local fp3 = require("fp.fp3")
local BattleWorld = require("core.BattleWorld")
local SystemGroup = require("core.SystemGroup")
local MoveCommandSystem = require("movement.MoveCommandSystem")
local MoveSystem = require("movement.MoveSystem")

-- 创建世界
local world = BattleWorld.new({tickRate = 20})

-- 注册 System
local moveGroup = SystemGroup.new("Movement")
moveGroup:addSystem(MoveCommandSystem.new())
moveGroup:addSystem(MoveSystem.new())
world:addGroup(moveGroup)

-- 创建实体
local store = world.store
local id = store:createEntity()
store:addComponent(id, "EntityIdentity", {entityId = 1, campId = 1})
store:addComponent(id, "Transform", {position = fp3.new(0,0,0), prevPosition = fp3.new(0,0,0)})
store:addComponent(id, "Velocity", {value = fp3.new(0,0,0)})

-- 输入命令并推进
world:applyFrameInputs(0, {{
    type = 1,  -- Move
    entityId = 1,
    directionX = fp.ONE,
    directionY = fp.ZERO,
}})
world:step(0)

-- 读取结果
local pos = store:getComponent(id, "Transform").position
print("x =", fp.toFloat(pos.x))  -- ~0.5 (10 speed * 1/20 tick)
```

### 完整战斗（含技能 & 伤害）

```lua
-- 参见 tests/test_smoke.lua 中的 buildWorld() 和 spawnEntity()
-- 完整链路：Move → Skill Cast → Hitbox Spawn → Hit Detect → Damage → Death
```

### 集成到 XLua

```lua
-- 在 hwgamemain 项目中，通过 require 路径加载：
-- 假设 LuaBattle/ 目录被放在 Lua 搜索路径下
local BattleWorld = require("LuaBattle.core.BattleWorld")
-- ... 其余同上
```

## 组件一览

| 组件名 | 字段 | 说明 |
|--------|------|------|
| `EntityIdentity` | `entityId`, `campId` | 实体逻辑 ID + 阵营 |
| `Transform` | `position{x,y,z}`, `prevPosition{x,y,z}` | 位置（定点数） |
| `Velocity` | `value{x,y,z}` | 速度（每帧由 MoveCommandSystem 重写） |
| `Attribute` | `maxHp`, `hp`, `shield` | 属性值 |
| `LifeState` | `value` (0=Alive, 1=Dead) | 生命状态 |
| `SkillState` | `phase`, `activeSkillId`, `phaseTimer`, `cooldowns[]` | 技能状态 |
| `DamageRequest` | `attackerId`, `rawDamage` | 伤害请求（瞬态，当帧消费） |
| `Hitbox` | `ownerId`, `center`, `halfExtents`, `damage`, `validTick` | 碰撞体（瞬态实体） |
| `HitResult` | `hit` | 命中标记（防止同帧重复命中） |
| `BuffSlots` | `list[]{buffId, stackCount, remainingTime}` | Buff 槽位 |
| `BuffApplyRequest` | `buffId`, `stacks`, `durationSecs`, `sourceEntityId` | Buff 施加请求 |

## 事件类型

| 值 | 名称 | 说明 |
|----|------|------|
| 2 | EntityDied | 实体死亡 |
| 3 | DamageApplied | 伤害生效 |
| 5 | SkillStarted | 技能开始施法 |
| 6 | SkillEnded | 技能施法完成 |
| 7 | BuffAdded | Buff 被施加 |
| 8 | BuffRemoved | Buff 过期移除 |
| 9 | HitConfirmed | 命中确认 |

## 测试

```bash
cd LuaBattle/tests
lua test_fp.lua      # 定点数 28 项
lua test_store.lua   # EntityStore 16 项
lua test_smoke.lua   # 全链路 9 项
```

## 与 C# OOP 版的关系

| C# (com.battle.oop.*) | Lua (LuaBattle/) | 映射方式 |
|------------------------|------------------|---------|
| `OopEntityStore` | `core/EntityStore.lua` | Dict<Type,Dict<int,obj>> → table[name][id] |
| `IOopSystem` | `system:onUpdate(ctx)` | interface → duck typing |
| `OopSystemGroup` | `core/SystemGroup.lua` | 有序列表 |
| `BattleWorldOop` | `core/BattleWorld.lua` | 1:1 |
| `fp` struct (Q31.32) | `fp.lua` integer | raw int64 直接存储 |
| `fp3` struct | `fp3.lua` table `{x,y,z}` | 三字段 table |
| Component class | Component table | `new()` → `{field=val}` |

确定性要求为"逻辑一致"，不要求 bit-exact（定点数除法实现允许 ±1 LSB 误差）。
