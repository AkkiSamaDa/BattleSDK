local BattleSession = {}
BattleSession.__index = BattleSession

function BattleSession.new(kernel, world)
    local self = setmetatable({}, BattleSession)
    self._kernel = kernel
    self._world = world
    self._sync = kernel:resolve("ISyncModule")
    self._started = false
    return self
end

function BattleSession:start()
    if self._started then return end
    self._started = true
    for _, mod in ipairs(self._kernel:getModules()) do
        if mod.onStart then mod:onStart() end
    end
end

function BattleSession:update(deltaTime)
    if not self._started then return end
    self._sync:update(deltaTime)
end

function BattleSession:dispose()
    if not self._started then return end
    for _, mod in ipairs(self._kernel:getModules()) do
        if mod.onStop then mod:onStop() end
    end
    self._world:dispose()
end

return BattleSession
