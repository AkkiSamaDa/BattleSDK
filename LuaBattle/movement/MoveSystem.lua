local fp3 = require("fp.fp3")

local MoveSystem = {}
MoveSystem.__index = MoveSystem

function MoveSystem.new()
    local self = setmetatable({}, MoveSystem)
    self._store = nil
    self._tickInterval = 0
    return self
end

function MoveSystem:onCreate(ctx)
    self._store = ctx.store
    self._tickInterval = ctx.config.tickInterval
end

function MoveSystem:onUpdate(ctx)
    local store = self._store
    local dt = self._tickInterval
    local ids = store:query("Transform")
    for i = 1, #ids do
        local id = ids[i]
        if store:hasComponent(id, "Velocity") then
            local t = store:getComponent(id, "Transform")
            local v = store:getComponent(id, "Velocity")
            t.prevPosition = {x = t.position.x, y = t.position.y, z = t.position.z}
            t.position = fp3.add(t.position, fp3.mulScalar(v.value, dt))
        end
    end
end

return MoveSystem
