# Lua Battle Demo 实施计划

## 目标

做出一个可演示的 Unity Demo，证明 Lua Battle SDK 能实际驱动游戏战斗。

**演示效果**：场景中两个角色，WASD 移动，J 键攻击，头顶血条，受击反馈，死亡消失。全部战斗逻辑在 Lua 层运行。

---

## Demo 分层架构

```
┌─────────────────────────────────────────────────┐
│              Unity 表现层 (C#)                    │
│  · GameObject 位置同步                           │
│  · 血条 UI                                      │
│  · 受击闪红 / 死亡动画                           │
│  · 输入采集 (WASD/J)                            │
└────────────────────┬────────────────────────────┘
                     │ XLua 桥接
                     │ · C# → Lua: 注入命令
                     │ · Lua → C#: 查询状态 / 事件回调
┌────────────────────▼────────────────────────────┐
│              Lua 仿真层                          │
│  · BattleWorld (EntityStore + Systems)          │
│  · 定点数运算                                    │
│  · 确定性 Tick                                   │
└─────────────────────────────────────────────────┘
```

---

## 阶段划分

### Phase 1：XLua 环境搭通（0.5 天）

**目标**：Unity Play 后能成功执行 Lua 代码，require LuaBattle 模块。

**任务**：
1. 验证 XLua 在 BattleSDK 项目中编译通过
2. 创建 `LuaBattleEnv.cs` — 管理 LuaEnv 生命周期 + 自定义 Loader
3. 编写验证脚本：`Start()` 中执行 `require("fp.fp")` 并 print 结果
4. 确认所有 LuaBattle 模块 require 链路无报错

**产出**：Console 输出 `[LuaBattle] All modules loaded OK`

---

### Phase 2：Lua 仿真跑起来（0.5 天）

**目标**：Unity 中每帧驱动 Lua 战斗世界 tick，Console 可观察状态变化。

**任务**：
1. 创建 `LuaBattleBridge.cs` — C# 侧战斗管理器
   - `Init()`: 执行 Lua 初始化脚本，创建 world + 生成实体
   - `Tick(deltaTime)`: 调用 Lua sync:update()
   - `GetEntityState(entityId)`: 从 Lua 查询 position/hp/lifeState
   - `InjectCommand(cmd)`: 向 Lua 注入 BattleCommand
2. 编写 Lua 侧入口脚本 `demo/init.lua`
   - 创建完整 BattleWorld（所有 SystemGroup）
   - 生成 Player (id=1) + Enemy (id=2)
   - 暴露查询接口给 C#
3. 验证：Play 后 Console 每秒输出 20 次 tick 日志

**产出**：战斗仿真在后台静默运行，可通过 Console 确认

---

### Phase 3：场景搭建 + 角色显示（0.5 天）

**目标**：场景中看到两个角色，位置由 Lua 仿真驱动。

**任务**：
1. 创建 Unity 场景 `LuaBattleDemo.scene`
   - 平面 (Ground)
   - 摄像机（俯视 45°）
   - 光源
2. 创建角色 Prefab `BattleEntity.prefab`
   - Capsule 模型（Player 蓝色 / Enemy 红色）
   - 挂载 `EntityView.cs` 脚本
3. `EntityView.cs`
   - 持有 entityId
   - 每帧从 `LuaBattleBridge.GetEntityState(entityId)` 读取 position
   - 将定点数 position 转为 Unity Vector3 设置 transform.position
4. `DemoSceneManager.cs`
   - Start: 调用 Bridge.Init()，Instantiate 两个 EntityView
   - Update: 调用 Bridge.Tick(Time.deltaTime)

**产出**：两个胶囊体站在场景中，位置由 Lua 计算

---

### Phase 4：输入控制移动（0.5 天）

**目标**：WASD 控制玩家角色移动，动作流畅。

**任务**：
1. `PlayerInput.cs`
   - 每帧检测 WASD 输入
   - 将方向转为 BattleCommand (type=Move, direction)
   - 通过 Bridge.InjectCommand() 注入 Lua
2. Lua 侧确认 MoveCommandSystem 正确处理命令
3. EntityView 的位置同步加入插值平滑：
   - Lua tick 20Hz，渲染 60Hz
   - 用 `Vector3.Lerp(prevPos, curPos, alpha)` 插值
4. 调整移动速度让手感合适（在 Lua 侧改 MoveCommandSystem 的 moveSpeed）

**产出**：WASD 流畅控制蓝色胶囊移动

---

### Phase 5：攻击 + 伤害 + 血条（1 天）

**目标**：按 J 释放技能，敌人掉血，头顶血条实时显示。

**任务**：
1. 输入扩展：J 键 → SkillCast 命令注入 Lua
2. 血条 UI
   - 创建 `HealthBar.prefab`：World Space Canvas + Slider
   - 挂载到 EntityView 子物体
   - 每帧从 Bridge 读取 hp/maxHp 更新 fill
3. 事件监听（两种方案选一）：
   - **方案 A（轮询）**：C# 每帧查询 Lua 的 hp 变化，简单直接
   - **方案 B（回调）**：Lua drainEvents 后通过 Action 回调 C# → 更精确
   - **推荐先用方案 A**，后续优化时改 B
4. 受击反馈：hp 变化时材质闪红 0.2 秒
5. 验证完整链路：J 键 → SkillCast → 施法倒计时 → Hitbox 生成 → 碰撞检测 → 扣血 → 血条变化

**产出**：按 J 敌人掉血 + 血条下降 + 闪红

---

### Phase 6：死亡 + 重生 + 打磨（0.5 天）

**目标**：敌人死亡消失，可复活；整体体验流畅。

**任务**：
1. 死亡表现：
   - 检测到 lifeState == Dead
   - 播放缩小/淡出动画（DOTween 或简单 Lerp）
   - 隐藏 GameObject
2. 重生机制：
   - 3 秒后 Lua 侧重置 hp + lifeState
   - C# 侧检测复活 → 重新显示 + 重置位置
3. 打磨：
   - 攻击时玩家播放简单的前冲动作（transform 偏移 + 回弹）
   - 攻击音效（可选）
   - 场景美化：加个地面材质 + 环境光调整
4. 最终验证：完整循环 → 移动 → 攻击 → 掉血 → 死亡 → 重生 → 再次攻击

**产出**：可循环演示的完整战斗 Demo

---

### Phase 7（可选）：热更新演示

**目标**：运行时修改 Lua 脚本，效果立刻变化。

**任务**：
1. 加一个 UI 按钮 "Reload Lua"
2. 点击后重新加载 Lua 环境，重新初始化战斗
3. 演示流程：
   - 运行 Demo → 攻击敌人掉 20 血
   - 暂停不退出，手动改 `DefaultSkillEffectExecutor.lua` 的 damage 为 50
   - 点击 Reload → 再攻击 → 掉 50 血
4. 证明"不发版改数值"的价值

---

## 关键技术方案

### C# ↔ Lua 通信接口

```csharp
// C# 侧
public class LuaBattleBridge
{
    private LuaFunction _fnTick;
    private LuaFunction _fnInjectCommand;
    private LuaFunction _fnGetState;

    public void Init();
    public void Tick(float dt);
    public void InjectCommand(int entityId, int type, float dirX, float dirY, int skillId);
    public EntityState GetEntityState(int entityId);
}

public struct EntityState
{
    public float x, y, z;
    public float hp, maxHp;
    public int lifeState;  // 0=Alive, 1=Dead
}
```

```lua
-- Lua 侧暴露接口
function BattleAPI.tick(dt) ... end
function BattleAPI.injectCommand(entityId, type, dirX, dirY, skillId) ... end
function BattleAPI.getState(entityId) return x, y, z, hp, maxHp, lifeState end
```

### 坐标系映射

```
Lua 定点数 fp (Q31.32)  →  C# float  →  Unity Vector3
fp.toFloat(pos.x)       →  float x   →  transform.position.x
```

Lua 中 1 个单位 = Unity 中 1 米。移动速度 10 = 10 米/秒。

### 插值方案

```csharp
// 20Hz tick，60Hz 渲染
// 每个 EntityView 缓存上一帧和当前帧的 position
void LateUpdate()
{
    float alpha = bridge.GetInterpolationAlpha();
    transform.position = Vector3.Lerp(prevPos, curPos, alpha);
}
```

---

## 文件清单预估

```
Assets/BattleSandbox/
├── Scripts/Lua/
│   ├── LuaBattleEnv.cs          Phase 1
│   ├── LuaBattleBridge.cs       Phase 2
│   ├── DemoSceneManager.cs      Phase 3
│   ├── EntityView.cs            Phase 3
│   ├── PlayerInput.cs           Phase 4
│   └── HealthBar.cs             Phase 5
├── Prefabs/
│   ├── BattleEntity.prefab      Phase 3
│   └── HealthBar.prefab         Phase 5
└── Scenes/
    └── LuaBattleDemo.scene       Phase 3

LuaBattle/
└── demo/
    └── init.lua                  Phase 2（Lua 侧入口）
```

---

## 时间线

| Phase | 内容 | 工时 | 累计 |
|-------|------|------|------|
| 1 | XLua 环境搭通 | 0.5 天 | 0.5 天 |
| 2 | Lua 仿真跑起来 | 0.5 天 | 1 天 |
| 3 | 场景 + 角色显示 | 0.5 天 | 1.5 天 |
| 4 | 输入控制移动 | 0.5 天 | 2 天 |
| 5 | 攻击 + 伤害 + 血条 | 1 天 | 3 天 |
| 6 | 死亡 + 重生 + 打磨 | 0.5 天 | 3.5 天 |
| 7 | 热更新演示（可选） | 0.5 天 | 4 天 |

---

## 里程碑检查点

| 节点 | 标准 | 可演示？ |
|------|------|---------|
| Phase 2 完成 | Console 输出 tick 推进日志 | ❌ 只有日志 |
| Phase 4 完成 | WASD 控制角色移动 | ⚠️ 能看但不够 |
| **Phase 5 完成** | **攻击 + 掉血 + 血条** | **✅ 最小可演示** |
| Phase 6 完成 | 完整战斗循环 | ✅ 完整演示 |

**Phase 5 是"能不能分享"的分水岭。**

---

## 风险与预案

| 风险 | 影响 | 预案 |
|------|------|------|
| XLua 编译报错 | Phase 1 阻塞 | 删除 Examples/Tutorial 目录减少依赖 |
| Lua ↔ C# 数据传递性能 | 帧率下降 | 批量查询替代逐帧轮询 |
| 插值抖动 | 视觉不流畅 | 用固定步长 + 帧内 alpha 插值 |
| 技能时序不对 | 按 J 无反应 | 加 Console 日志追踪命令→技能→碰撞链路 |
