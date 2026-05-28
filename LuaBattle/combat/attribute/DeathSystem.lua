local fp = require("fp.fp")

local ALIVE = 0
local DEAD = 1
local EVENT_DIED = 2

local DeathSystem = {}
DeathSystem.__index = DeathSystem

function DeathSystem.new()
    local self = setmetatable({}, DeathSystem)
    self._store = nil
    return self
end

function DeathSystem:onCreate(ctx)
    self._store = ctx.store
end

function DeathSystem:onUpdate(ctx)
    local store = self._store
    local ids = store:query("Attribute")
    for i = 1, #ids do
        local id = ids[i]
        if not store:hasComponent(id, "LifeState") then goto continue end
        local life = store:getComponent(id, "LifeState")
        if life.value ~= ALIVE then goto continue end

        local attr = store:getComponent(id, "Attribute")
        if attr.hp > fp.ZERO then goto continue end

        life.value = DEAD

        local entityId = id
        if store:hasComponent(id, "EntityIdentity") then
            entityId = store:getComponent(id, "EntityIdentity").entityId
        end

        ctx.eventQueue[#ctx.eventQueue + 1] = {
            type = EVENT_DIED,
            sourceId = entityId,
            targetId = entityId,
            tick = ctx.currentTick,
        }

        ::continue::
    end
end

return DeathSystem
