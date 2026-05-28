local HitboxLifetimeSystem = {}
HitboxLifetimeSystem.__index = HitboxLifetimeSystem

function HitboxLifetimeSystem.new()
    local self = setmetatable({}, HitboxLifetimeSystem)
    self._store = nil
    return self
end

function HitboxLifetimeSystem:onCreate(ctx)
    self._store = ctx.store
end

function HitboxLifetimeSystem:onUpdate(ctx)
    local store = self._store

    local hitResults = store:query("HitResult")
    for i = 1, #hitResults do
        store:removeComponent(hitResults[i], "HitResult")
    end

    local hitboxIds = store:query("Hitbox")
    for i = 1, #hitboxIds do
        local id = hitboxIds[i]
        local hb = store:getComponent(id, "Hitbox")
        if hb.validTick < ctx.currentTick then
            store:destroyEntity(id)
        end
    end
end

return HitboxLifetimeSystem
