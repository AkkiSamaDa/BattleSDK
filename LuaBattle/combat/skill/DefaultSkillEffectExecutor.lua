local fp = require("fp.fp")
local fp3 = require("fp.fp3")

local DEFAULT_HALF_EXTENT = fp.fromInt(6)
local DEFAULT_DAMAGE = fp.fromInt(20)

local DefaultSkillEffectExecutor = {}
DefaultSkillEffectExecutor.__index = DefaultSkillEffectExecutor

function DefaultSkillEffectExecutor.new()
    return setmetatable({}, DefaultSkillEffectExecutor)
end

function DefaultSkillEffectExecutor:execute(ctx, store)
    local id = store:createEntity()
    store:addComponent(id, "Hitbox", {
        ownerId = ctx.casterEntityId,
        center = {x = ctx.casterPosition.x, y = ctx.casterPosition.y, z = ctx.casterPosition.z},
        halfExtents = fp3.new(DEFAULT_HALF_EXTENT, DEFAULT_HALF_EXTENT, DEFAULT_HALF_EXTENT),
        damage = DEFAULT_DAMAGE,
        validTick = ctx.tick,
    })
end

return DefaultSkillEffectExecutor
