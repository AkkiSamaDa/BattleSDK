local fp = require("fp.fp")
local fpmath = require("fp.fpmath")

local EVENT_HIT = 9

local HitDetectSystem = {}
HitDetectSystem.__index = HitDetectSystem

function HitDetectSystem.new()
    local self = setmetatable({}, HitDetectSystem)
    self._store = nil
    self._hitThisTick = {}
    return self
end

function HitDetectSystem:onCreate(ctx)
    self._store = ctx.store
end

function HitDetectSystem:onUpdate(ctx)
    local store = self._store
    local hitboxIds = store:query("Hitbox")
    if #hitboxIds == 0 then return end

    local targetIds = store:query("Transform")
    local hitThisTick = {}

    for i = 1, #hitboxIds do
        local hb = store:getComponent(hitboxIds[i], "Hitbox")

        for j = 1, #targetIds do
            local tId = targetIds[j]
            if not store:hasComponent(tId, "EntityIdentity") then goto nextTarget end
            if store:hasComponent(tId, "HitResult") then goto nextTarget end

            local identity = store:getComponent(tId, "EntityIdentity")
            if identity.entityId == hb.ownerId then goto nextTarget end

            local t = store:getComponent(tId, "Transform")
            local dx = t.position.x - hb.center.x
            local dy = t.position.y - hb.center.y
            local dz = t.position.z - hb.center.z

            local inside = fpmath.abs(dx) <= hb.halfExtents.x
                       and fpmath.abs(dy) <= hb.halfExtents.y
                       and fpmath.abs(dz) <= hb.halfExtents.z

            if not inside then goto nextTarget end
            if hitThisTick[tId] then goto nextTarget end

            hitThisTick[tId] = true

            store:addComponent(tId, "DamageRequest", {
                attackerId = hb.ownerId,
                rawDamage = hb.damage,
            })
            store:addComponent(tId, "HitResult", { hit = true })

            ctx.eventQueue[#ctx.eventQueue + 1] = {
                type = EVENT_HIT,
                sourceId = hb.ownerId,
                targetId = identity.entityId,
                tick = ctx.currentTick,
            }

            ::nextTarget::
        end
    end
end

return HitDetectSystem
