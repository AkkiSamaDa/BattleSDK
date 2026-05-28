local EntityStore = {}
EntityStore.__index = EntityStore

function EntityStore.new()
    local self = setmetatable({}, EntityStore)
    self._components = {}
    self._entities = {}
    self._nextId = 1
    return self
end

function EntityStore:createEntity()
    local id = self._nextId
    self._nextId = id + 1
    self._entities[id] = true
    return id
end

function EntityStore:destroyEntity(id)
    self._entities[id] = nil
    for _, dict in pairs(self._components) do
        dict[id] = nil
    end
end

function EntityStore:entityExists(id)
    return self._entities[id] == true
end

function EntityStore:addComponent(id, name, data)
    if not self._entities[id] then
        error("EntityStore: entity " .. id .. " does not exist")
    end
    local dict = self._components[name]
    if not dict then
        dict = {}
        self._components[name] = dict
    end
    if dict[id] then
        error("EntityStore: entity " .. id .. " already has component " .. name)
    end
    dict[id] = data
end

function EntityStore:removeComponent(id, name)
    local dict = self._components[name]
    if dict then dict[id] = nil end
end

function EntityStore:hasComponent(id, name)
    local dict = self._components[name]
    return dict ~= nil and dict[id] ~= nil
end

function EntityStore:getComponent(id, name)
    local dict = self._components[name]
    if not dict or not dict[id] then
        error("EntityStore: entity " .. id .. " does not have component " .. name)
    end
    return dict[id]
end

function EntityStore:setComponent(id, name, data)
    local dict = self._components[name]
    if not dict or not dict[id] then
        error("EntityStore: entity " .. id .. " does not have component " .. name)
    end
    dict[id] = data
end

function EntityStore:query(name)
    local dict = self._components[name]
    if not dict then return {} end
    local result = {}
    for id in pairs(dict) do
        result[#result + 1] = id
    end
    return result
end

function EntityStore:getAllEntityIds()
    local result = {}
    for id in pairs(self._entities) do
        result[#result + 1] = id
    end
    return result
end

return EntityStore
