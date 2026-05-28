local fp = require("fp.fp")
local fp3 = require("fp.fp3")
local fpmath = require("fp.fpmath")

local MoveCommandSystem = {}
MoveCommandSystem.__index = MoveCommandSystem

local COMMAND_MOVE = 1
local DEFAULT_MOVE_SPEED = fp.fromInt(10)

function MoveCommandSystem.new(moveSpeed)
    local self = setmetatable({}, MoveCommandSystem)
    self._moveSpeed = moveSpeed or DEFAULT_MOVE_SPEED
    self._store = nil
    return self
end

function MoveCommandSystem:onCreate(ctx)
    self._store = ctx.store
end

function MoveCommandSystem:onUpdate(ctx)
    local store = self._store
    local ids = store:query("Velocity")
    for i = 1, #ids do
        store:getComponent(ids[i], "Velocity").value = fp3.new(0, 0, 0)
    end

    local commands = ctx.frameCommands
    for i = 1, #commands do
        local cmd = commands[i]
        if cmd.type == COMMAND_MOVE then
            local entities = store:query("Velocity")
            for j = 1, #entities do
                local eid = entities[j]
                if store:hasComponent(eid, "EntityIdentity") then
                    local identity = store:getComponent(eid, "EntityIdentity")
                    if identity.entityId == cmd.entityId then
                        local dirX = cmd.directionX or 0
                        local dirY = cmd.directionY or 0
                        local dir = fp3.new(dirX, 0, dirY)
                        local mag = fp3.magnitude(dir)
                        if mag > 0 then
                            dir = fp3.divScalar(dir, mag)
                        end
                        store:getComponent(eid, "Velocity").value = fp3.mulScalar(dir, self._moveSpeed)
                        break
                    end
                end
            end
        end
    end
end

return MoveCommandSystem
