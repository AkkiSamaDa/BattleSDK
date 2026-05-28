local LocalSyncModule = {}
LocalSyncModule.__index = LocalSyncModule

function LocalSyncModule.new(world, commandSource, eventBus, tickRate)
    local self = setmetatable({}, LocalSyncModule)
    self._world = world
    self._commandSource = commandSource
    self._eventBus = eventBus
    self._tickInterval = 1.0 / tickRate
    self._accumulator = 0
    self._currentTick = 0
    return self
end

function LocalSyncModule:update(deltaTime)
    self._accumulator = self._accumulator + deltaTime

    local maxTicks = 10
    local fired = 0
    while self._accumulator >= self._tickInterval and fired < maxTicks do
        self._accumulator = self._accumulator - self._tickInterval
        self:advanceTick()
        fired = fired + 1
    end

    if fired >= maxTicks then
        self._accumulator = 0
    end
end

function LocalSyncModule:advanceTick()
    local commands = {}
    if self._commandSource and self._commandSource.dequeue then
        self._commandSource:dequeue(commands)
    end

    self._world:applyFrameInputs(self._currentTick, commands)
    self._world:step(self._currentTick)

    local events = self._world:drainEvents()
    if self._eventBus and #events > 0 then
        self._eventBus:dispatchAll(events)
    end

    self._currentTick = self._currentTick + 1
end

function LocalSyncModule:onStart() end
function LocalSyncModule:onStop() end

return LocalSyncModule
