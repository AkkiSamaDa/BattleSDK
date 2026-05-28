local fp = require("fp.fp")

local COMMAND_SKILL = 2
local PHASE_IDLE = 0
local PHASE_CASTING = 1
local EVENT_SKILL_STARTED = 5
local DEFAULT_CAST_DURATION = fp.fromFloat(0.5)

local SkillCastSystem = {}
SkillCastSystem.__index = SkillCastSystem

function SkillCastSystem.new(castDuration)
    local self = setmetatable({}, SkillCastSystem)
    self._castDuration = castDuration or DEFAULT_CAST_DURATION
    self._store = nil
    return self
end

function SkillCastSystem:onCreate(ctx)
    self._store = ctx.store
end

function SkillCastSystem:onUpdate(ctx)
    local store = self._store
    local commands = ctx.frameCommands

    for i = 1, #commands do
        local cmd = commands[i]
        if cmd.type == COMMAND_SKILL then
            local entities = store:query("SkillState")
            for j = 1, #entities do
                local eid = entities[j]
                if store:hasComponent(eid, "EntityIdentity") then
                    local identity = store:getComponent(eid, "EntityIdentity")
                    if identity.entityId == cmd.entityId then
                        local state = store:getComponent(eid, "SkillState")
                        if state.phase ~= PHASE_IDLE then break end
                        if self:isOnCooldown(state, cmd.skillId) then break end

                        state.phase = PHASE_CASTING
                        state.activeSkillId = cmd.skillId
                        state.phaseTimer = self._castDuration

                        local entityId = identity.entityId
                        ctx.eventQueue[#ctx.eventQueue + 1] = {
                            type = EVENT_SKILL_STARTED,
                            sourceId = entityId,
                            targetId = entityId,
                            tick = ctx.currentTick,
                            data0 = cmd.skillId,
                        }
                        break
                    end
                end
            end
        end
    end
end

function SkillCastSystem:isOnCooldown(state, skillId)
    for k = 1, #state.cooldowns do
        if state.cooldowns[k].skillId == skillId then return true end
    end
    return false
end

return SkillCastSystem
