local SystemGroup = {}
SystemGroup.__index = SystemGroup

function SystemGroup.new(name)
    local self = setmetatable({}, SystemGroup)
    self.name = name or "unnamed"
    self._systems = {}
    return self
end

function SystemGroup:addSystem(system)
    self._systems[#self._systems + 1] = system
end

function SystemGroup:onCreate(ctx)
    for i = 1, #self._systems do
        local sys = self._systems[i]
        if sys.onCreate then sys:onCreate(ctx) end
    end
end

function SystemGroup:onUpdate(ctx)
    for i = 1, #self._systems do
        self._systems[i]:onUpdate(ctx)
    end
end

function SystemGroup:onDestroy(ctx)
    for i = #self._systems, 1, -1 do
        local sys = self._systems[i]
        if sys.onDestroy then sys:onDestroy(ctx) end
    end
end

return SystemGroup
