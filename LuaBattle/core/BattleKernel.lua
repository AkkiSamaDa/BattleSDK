local BattleKernel = {}
BattleKernel.__index = BattleKernel

function BattleKernel.new()
    local self = setmetatable({}, BattleKernel)
    self._services = {}
    self._multiServices = {}
    self._modules = {}
    return self
end

function BattleKernel:register(key, service)
    if self._services[key] then
        error("BattleKernel: " .. key .. " already registered")
    end
    self._services[key] = service
end

function BattleKernel:registerIfAbsent(key, service)
    if not self._services[key] then
        self._services[key] = service
    end
end

function BattleKernel:isRegistered(key)
    return self._services[key] ~= nil
end

function BattleKernel:resolve(key)
    local s = self._services[key]
    if not s then error("BattleKernel: " .. key .. " not registered") end
    return s
end

function BattleKernel:registerMany(key, service)
    local list = self._multiServices[key]
    if not list then
        list = {}
        self._multiServices[key] = list
    end
    list[#list + 1] = service
end

function BattleKernel:resolveAll(key)
    return self._multiServices[key] or {}
end

function BattleKernel:addModule(mod)
    self._modules[#self._modules + 1] = mod
end

function BattleKernel:getModules()
    return self._modules
end

return BattleKernel
