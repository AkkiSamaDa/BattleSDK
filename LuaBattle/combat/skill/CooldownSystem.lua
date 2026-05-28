local fp = require("fp.fp")

local CooldownSystem = {}
CooldownSystem.__index = CooldownSystem

function CooldownSystem.new()
    local self = setmetatable({}, CooldownSystem)
    self._store = nil
    self._tickInterval = 0
    return self
end

function CooldownSystem:onCreate(ctx)
    self._store = ctx.store
    self._tickInterval = ctx.config.tickInterval
end

function CooldownSystem:onUpdate(ctx)
    local store = self._store
    local dt = self._tickInterval
    local ids = store:query("SkillState")

    for i = 1, #ids do
        local state = store:getComponent(ids[i], "SkillState")
        local cds = state.cooldowns
        for k = #cds, 1, -1 do
            cds[k].remaining = cds[k].remaining - dt
            if cds[k].remaining <= fp.ZERO then
                table.remove(cds, k)
            end
        end
    end
end

return CooldownSystem
