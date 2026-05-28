package.path = package.path .. ";../?.lua"

local EntityStore = require("core.EntityStore")

local passed = 0
local failed = 0

local function check(name, cond)
    if cond then
        passed = passed + 1
    else
        failed = failed + 1
        print("FAIL: " .. name)
    end
end

local function shouldError(name, fn)
    local ok = pcall(fn)
    if not ok then
        passed = passed + 1
    else
        failed = failed + 1
        print("FAIL (expected error): " .. name)
    end
end

print("=== EntityStore tests ===")

local store = EntityStore.new()

local id1 = store:createEntity()
local id2 = store:createEntity()
check("createEntity returns different ids", id1 ~= id2)
check("entityExists", store:entityExists(id1) and store:entityExists(id2))

store:addComponent(id1, "Pos", {x = 10, y = 20})
check("hasComponent after add", store:hasComponent(id1, "Pos"))
check("not hasComponent other entity", not store:hasComponent(id2, "Pos"))

local pos = store:getComponent(id1, "Pos")
check("getComponent returns correct data", pos.x == 10 and pos.y == 20)

pos.x = 99
local pos2 = store:getComponent(id1, "Pos")
check("component is reference (mutable)", pos2.x == 99)

store:setComponent(id1, "Pos", {x = 50, y = 60})
check("setComponent replaces", store:getComponent(id1, "Pos").x == 50)

store:removeComponent(id1, "Pos")
check("removeComponent works", not store:hasComponent(id1, "Pos"))

store:addComponent(id1, "A", {v = 1})
store:addComponent(id2, "A", {v = 2})
local ids = store:query("A")
check("query returns correct count", #ids == 2)

store:destroyEntity(id2)
check("destroyEntity removes entity", not store:entityExists(id2))
check("destroyEntity removes components", not store:hasComponent(id2, "A"))

local ids2 = store:query("A")
check("query after destroy", #ids2 == 1)

shouldError("addComponent to non-existent entity", function()
    store:addComponent(999, "X", {})
end)

shouldError("addComponent duplicate", function()
    store:addComponent(id1, "A", {})
end)

shouldError("getComponent missing", function()
    store:getComponent(id1, "Missing")
end)

local querySnap = store:query("A")
store:addComponent(store:createEntity(), "A", {v = 99})
check("query returns snapshot (not live)", #querySnap == 1)

print(string.format("\n=== Results: %d passed, %d failed ===", passed, failed))
if failed > 0 then os.exit(1) end
