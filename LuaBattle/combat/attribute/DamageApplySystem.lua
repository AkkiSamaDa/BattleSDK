local fp = require("fp.fp")
local fpmath = require("fp.fpmath")

local ALIVE = 0
local EVENT_DAMAGE = 3

local DamageApplySystem = {}
DamageApplySystem.__index = DamageApplySystem

function DamageApplySystem.new()
    local self = setmetatable({}, DamageApplySystem)
    self._store = nil
    return self
end

function DamageApplySystem:onCreate(ctx)
    self._store = ctx.store
end

function DamageApplySystem:onUpdate(ctx)
    local store = self._store
    local ids = store:query("DamageRequest")
    for i = 1, #ids do
        local id = ids[i]
        local req = store:getComponent(id, "DamageRequest")
        store:removeComponent(id, "DamageRequest")

        if not store:hasComponent(id, "LifeState") then goto continue end
        local life = store:getComponent(id, "LifeState")
        if life.value ~= ALIVE then goto continue end

        if not store:hasComponent(id, "Attribute") then goto continue end
        local attr = store:getComponent(id, "Attribute")

        local damage = fpmath.max(req.rawDamage, fp.ZERO)
        attr.hp = fpmath.max(attr.hp - damage, fp.ZERO)

        local entityId = id
        if store:hasComponent(id, "EntityIdentity") then
            entityId = store:getComponent(id, "EntityIdentity").entityId
        end

        ctx.eventQueue[#ctx.eventQueue + 1] = {
            type = EVENT_DAMAGE,
            sourceId = req.attackerId,
            targetId = entityId,
            tick = ctx.currentTick,
            data0 = damage,
        }

        ::continue::
    end
end

return DamageApplySystem
