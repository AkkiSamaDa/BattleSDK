package.path = package.path .. ";../?.lua"

local fp = require("fp.fp")
local fp3 = require("fp.fp3")
local EntityStore = require("core.EntityStore")
local SystemGroup = require("core.SystemGroup")
local BattleWorld = require("core.BattleWorld")
local MoveCommandSystem = require("movement.MoveCommandSystem")
local MoveSystem = require("movement.MoveSystem")
local DamageApplySystem = require("combat.attribute.DamageApplySystem")
local DeathSystem = require("combat.attribute.DeathSystem")
local SkillCastSystem = require("combat.skill.SkillCastSystem")
local SkillPhaseSystem = require("combat.skill.SkillPhaseSystem")
local CooldownSystem = require("combat.skill.CooldownSystem")
local DefaultExecutor = require("combat.skill.DefaultSkillEffectExecutor")
local HitDetectSystem = require("combat.hitbox.HitDetectSystem")
local HitboxLifetimeSystem = require("combat.hitbox.HitboxLifetimeSystem")
local BuffApplySystem = require("combat.buff.BuffApplySystem")
local BuffTickSystem = require("combat.buff.BuffTickSystem")
local LocalSyncModule = require("sync.LocalSyncModule")

local passed = 0
local failed = 0

local function check(name, cond)
    if cond then
        passed = passed + 1
    else
        failed = failed + 1
        print("FAIL: " .. name)
    end
end

local COMMAND_MOVE = 1
local COMMAND_SKILL = 2

local function buildWorld()
    local world = BattleWorld.new({tickRate = 20})

    local executor = DefaultExecutor.new()

    local moveGroup = SystemGroup.new("Movement")
    moveGroup:addSystem(MoveCommandSystem.new())
    moveGroup:addSystem(MoveSystem.new())

    local skillGroup = SystemGroup.new("Skill")
    skillGroup:addSystem(SkillCastSystem.new())
    local phaseSystem = SkillPhaseSystem.new(nil, executor)
    skillGroup:addSystem(phaseSystem)
    skillGroup:addSystem(CooldownSystem.new())

    local hitboxGroup = SystemGroup.new("Hitbox")
    hitboxGroup:addSystem(HitboxLifetimeSystem.new())
    hitboxGroup:addSystem(HitDetectSystem.new())

    local damageGroup = SystemGroup.new("Damage")
    damageGroup:addSystem(DamageApplySystem.new())
    damageGroup:addSystem(DeathSystem.new())

    local buffGroup = SystemGroup.new("Buff")
    buffGroup:addSystem(BuffApplySystem.new())
    buffGroup:addSystem(BuffTickSystem.new())

    world:addGroup(moveGroup)
    world:addGroup(skillGroup)
    world:addGroup(hitboxGroup)
    world:addGroup(damageGroup)
    world:addGroup(buffGroup)

    return world
end

local function spawnEntity(store, entityId, campId, pos, hp)
    local id = store:createEntity()
    store:addComponent(id, "EntityIdentity", {entityId = entityId, campId = campId})
    store:addComponent(id, "Transform", {position = pos, prevPosition = fp3.new(0,0,0)})
    store:addComponent(id, "Velocity", {value = fp3.new(0,0,0)})
    store:addComponent(id, "Attribute", {maxHp = hp, hp = hp, shield = fp.ZERO})
    store:addComponent(id, "LifeState", {value = 0})
    store:addComponent(id, "SkillState", {phase = 0, activeSkillId = 0, phaseTimer = fp.ZERO, cooldowns = {}})
    return id
end

print("=== Smoke Test: Movement ===")
do
    local world = buildWorld()
    local store = world.store
    spawnEntity(store, 1, 1, fp3.new(0,0,0), fp.fromInt(100))

    world:applyFrameInputs(0, {{
        type = COMMAND_MOVE,
        entityId = 1,
        directionX = fp.ONE,
        directionY = fp.ZERO,
    }})
    world:step(0)

    local t = store:getComponent(1, "Transform")
    check("movement: x > 0 after step", t.position.x > 0)
    world:dispose()
end

print("=== Smoke Test: Move Command ===")
do
    local world = buildWorld()
    local store = world.store
    spawnEntity(store, 1, 1, fp3.new(0,0,0), fp.fromInt(100))

    world:applyFrameInputs(0, {{
        type = COMMAND_MOVE,
        entityId = 1,
        directionX = fp.ONE,
        directionY = fp.ZERO,
    }})
    world:step(0)

    local t = store:getComponent(1, "Transform")
    check("move cmd: x > 0", t.position.x > 0)
    world:dispose()
end

print("=== Smoke Test: Damage + Death ===")
do
    local world = buildWorld()
    local store = world.store
    local id = spawnEntity(store, 1, 1, fp3.new(0,0,0), fp.fromInt(10))

    store:addComponent(id, "DamageRequest", {attackerId = 99, rawDamage = fp.fromInt(100)})
    world:step(0)

    local life = store:getComponent(id, "LifeState")
    check("death: lifeState == Dead(1)", life.value == 1)

    local events = world:drainEvents()
    local hasDamage = false
    local hasDeath = false
    for _, ev in ipairs(events) do
        if ev.type == 3 then hasDamage = true end
        if ev.type == 2 then hasDeath = true end
    end
    check("death: DamageApplied event", hasDamage)
    check("death: EntityDied event", hasDeath)
    world:dispose()
end

print("=== Smoke Test: Skill → Hitbox → Damage ===")
do
    local world = buildWorld()
    local store = world.store
    spawnEntity(store, 1, 1, fp3.new(0,0,0), fp.fromInt(100))
    spawnEntity(store, 2, 2, fp3.new(fp.fromInt(3), 0, 0), fp.fromInt(50))

    world:applyFrameInputs(0, {{
        type = COMMAND_SKILL,
        entityId = 1,
        skillId = 1,
    }})

    for tick = 0, 29 do
        world:step(tick)
    end

    local enemyAttr = store:getComponent(2, "Attribute")
    check("skill chain: enemy took damage", enemyAttr.hp < fp.fromInt(50))
    world:dispose()
end

print("=== Smoke Test: LocalSyncModule ===")
do
    local world = buildWorld()
    local store = world.store
    spawnEntity(store, 1, 1, fp3.new(0,0,0), fp.fromInt(100))

    local cmdQueue = {}
    local cmdSource = {
        dequeue = function(_, output)
            for _, c in ipairs(cmdQueue) do output[#output+1] = c end
            for i = 1, #cmdQueue do cmdQueue[i] = nil end
        end
    }
    cmdQueue[1] = { type = COMMAND_MOVE, entityId = 1, directionX = fp.ONE, directionY = fp.ZERO }

    local events = {}
    local eventBus = { dispatchAll = function(_, evts) for _,e in ipairs(evts) do events[#events+1] = e end end }
    local sync = LocalSyncModule.new(world, cmdSource, eventBus, 20)

    sync:update(0.1)

    local t = store:getComponent(1, "Transform")
    check("sync: position advanced", t.position.x > 0)
    world:dispose()
end

print("=== Smoke Test: Snapshot ===")
do
    local world = buildWorld()
    local store = world.store
    spawnEntity(store, 1, 1, fp3.new(0,0,0), fp.fromInt(100))
    spawnEntity(store, 2, 2, fp3.new(fp.fromInt(5), 0, 0), fp.fromInt(50))

    world:step(0)
    local snap = world:exportSnapshot()
    check("snapshot: tick == 0", snap.tick == 0)
    check("snapshot: 2 entities", #snap.entities == 2)
    world:dispose()
end

print(string.format("\n=== Results: %d passed, %d failed ===", passed, failed))
if failed > 0 then os.exit(1) end
