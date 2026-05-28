local fp = require("fp.fp")

local EVENT_BUFF_ADDED = 7

local BuffApplySystem = {}
BuffApplySystem.__index = BuffApplySystem

function BuffApplySystem.new()
    local self = setmetatable({}, BuffApplySystem)
    self._store = nil
    self._tickInterval = 0
    return self
end

function BuffApplySystem:onCreate(ctx)
    self._store = ctx.store
    self._tickInterval = ctx.config.tickInterval
end

function BuffApplySystem:onUpdate(ctx)
    local store = self._store
    local ids = store:query("BuffApplyRequest")

    for i = 1, #ids do
        local id = ids[i]
        local req = store:getComponent(id, "BuffApplyRequest")
        store:removeComponent(id, "BuffApplyRequest")

        if not store:hasComponent(id, "BuffSlots") then goto continue end
        local slots = store:getComponent(id, "BuffSlots")

        local duration = req.durationSecs
        if not duration or duration <= fp.ZERO then
            duration = self._tickInterval
        end

        local found = false
        for k = 1, #slots.list do
            if slots.list[k].buffId == req.buffId then
                local slot = slots.list[k]
                local newStacks = slot.stackCount + (req.stacks or 1)
                slot.stackCount = newStacks > 255 and 255 or newStacks
                slot.remainingTime = duration
                found = true
                break
            end
        end

        if not found then
            slots.list[#slots.list + 1] = {
                buffId = req.buffId,
                stackCount = req.stacks or 1,
                remainingTime = duration,
            }
        end

        local entityId = id
        if store:hasComponent(id, "EntityIdentity") then
            entityId = store:getComponent(id, "EntityIdentity").entityId
        end
        ctx.eventQueue[#ctx.eventQueue + 1] = {
            type = EVENT_BUFF_ADDED,
            sourceId = req.sourceEntityId or 0,
            targetId = entityId,
            tick = ctx.currentTick,
            data0 = req.buffId,
        }

        ::continue::
    end
end

return BuffApplySystem
