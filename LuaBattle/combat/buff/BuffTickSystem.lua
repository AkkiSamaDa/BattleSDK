local fp = require("fp.fp")

local EVENT_BUFF_REMOVED = 8

local BuffTickSystem = {}
BuffTickSystem.__index = BuffTickSystem

function BuffTickSystem.new()
    local self = setmetatable({}, BuffTickSystem)
    self._store = nil
    self._tickInterval = 0
    return self
end

function BuffTickSystem:onCreate(ctx)
    self._store = ctx.store
    self._tickInterval = ctx.config.tickInterval
end

function BuffTickSystem:onUpdate(ctx)
    local store = self._store
    local dt = self._tickInterval
    local ids = store:query("BuffSlots")

    for i = 1, #ids do
        local id = ids[i]
        local slots = store:getComponent(id, "BuffSlots")
        local list = slots.list

        for k = #list, 1, -1 do
            list[k].remainingTime = list[k].remainingTime - dt
            if list[k].remainingTime <= fp.ZERO then
                local buffId = list[k].buffId
                table.remove(list, k)

                local entityId = id
                if store:hasComponent(id, "EntityIdentity") then
                    entityId = store:getComponent(id, "EntityIdentity").entityId
                end
                ctx.eventQueue[#ctx.eventQueue + 1] = {
                    type = EVENT_BUFF_REMOVED,
                    targetId = entityId,
                    tick = ctx.currentTick,
                    data0 = buffId,
                }
            end
        end
    end
end

return BuffTickSystem
