local EntityStore = require("core.EntityStore")
local fp = require("fp.fp")

local BattleWorld = {}
BattleWorld.__index = BattleWorld

function BattleWorld.new(config)
    local self = setmetatable({}, BattleWorld)
    self.store = EntityStore.new()
    self.config = config or { tickRate = 20 }
    self.config.tickInterval = fp.div(fp.ONE, fp.fromInt(self.config.tickRate))
    self._groups = {}
    self._eventQueue = {}
    self._pendingCommands = {}
    self._currentTick = 0
    self._created = false

    self.ctx = {
        store = self.store,
        config = self.config,
        frameCommands = self._pendingCommands,
        eventQueue = self._eventQueue,
        currentTick = 0,
    }
    return self
end

function BattleWorld:addGroup(group)
    self._groups[#self._groups + 1] = group
end

function BattleWorld:initialize()
    if self._created then return end
    self._created = true
    for i = 1, #self._groups do
        self._groups[i]:onCreate(self.ctx)
    end
end

function BattleWorld:step(tick)
    if not self._created then self:initialize() end

    self._currentTick = tick
    self.ctx.currentTick = tick
    self.ctx.frameCommands = self._pendingCommands

    for i = 1, #self._groups do
        self._groups[i]:onUpdate(self.ctx)
    end

    self._pendingCommands = {}
    self.ctx.frameCommands = self._pendingCommands
end

function BattleWorld:applyFrameInputs(tick, commands)
    if not commands then return end
    for i = 1, #commands do
        self._pendingCommands[#self._pendingCommands + 1] = commands[i]
    end
end

function BattleWorld:drainEvents()
    local events = self._eventQueue
    self._eventQueue = {}
    self.ctx.eventQueue = self._eventQueue
    return events
end

function BattleWorld:exportSnapshot()
    local ids = self.store:getAllEntityIds()
    local entities = {}
    for i = 1, #ids do
        local id = ids[i]
        local snap = { entityId = id, campId = 0 }
        if self.store:hasComponent(id, "EntityIdentity") then
            snap.campId = self.store:getComponent(id, "EntityIdentity").campId
        end
        entities[#entities + 1] = snap
    end
    return { tick = self._currentTick, entities = entities }
end

function BattleWorld:dispose()
    for i = #self._groups, 1, -1 do
        self._groups[i]:onDestroy(self.ctx)
    end
end

return BattleWorld
