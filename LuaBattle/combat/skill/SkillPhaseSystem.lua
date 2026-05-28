local fp = require("fp.fp")
local fp3 = require("fp.fp3")

local PHASE_CASTING = 1
local PHASE_IDLE = 0
local EVENT_SKILL_ENDED = 6
local DEFAULT_COOLDOWN = fp.fromInt(1)

local SkillPhaseSystem = {}
SkillPhaseSystem.__index = SkillPhaseSystem

function SkillPhaseSystem.new(cooldownDuration, executor)
    local self = setmetatable({}, SkillPhaseSystem)
    self._cooldownDuration = cooldownDuration or DEFAULT_COOLDOWN
    self._executor = executor
    self._store = nil
    self._tickInterval = 0
    return self
end

function SkillPhaseSystem:setExecutor(executor)
    self._executor = executor
end

function SkillPhaseSystem:onCreate(ctx)
    self._store = ctx.store
    self._tickInterval = ctx.config.tickInterval
end

function SkillPhaseSystem:onUpdate(ctx)
    local store = self._store
    local dt = self._tickInterval
    local ids = store:query("SkillState")

    for i = 1, #ids do
        local id = ids[i]
        local state = store:getComponent(id, "SkillState")
        if state.phase ~= PHASE_CASTING then goto continue end

        state.phaseTimer = state.phaseTimer - dt
        if state.phaseTimer > fp.ZERO then goto continue end

        local skillId = state.activeSkillId

        state.cooldowns[#state.cooldowns + 1] = {
            skillId = skillId,
            remaining = self._cooldownDuration,
        }

        state.phase = PHASE_IDLE
        state.activeSkillId = 0
        state.phaseTimer = fp.ZERO

        if self._executor then
            local position = fp3.ZERO
            if store:hasComponent(id, "Transform") then
                position = store:getComponent(id, "Transform").position
            end
            local entityId = id
            if store:hasComponent(id, "EntityIdentity") then
                entityId = store:getComponent(id, "EntityIdentity").entityId
            end
            self._executor:execute({
                casterEntityId = entityId,
                skillId = skillId,
                casterPosition = position,
                tick = ctx.currentTick,
            }, store)
        end

        local entityId = id
        if store:hasComponent(id, "EntityIdentity") then
            entityId = store:getComponent(id, "EntityIdentity").entityId
        end
        ctx.eventQueue[#ctx.eventQueue + 1] = {
            type = EVENT_SKILL_ENDED,
            sourceId = entityId,
            targetId = entityId,
            tick = ctx.currentTick,
            data0 = skillId,
        }

        ::continue::
    end
end

return SkillPhaseSystem
