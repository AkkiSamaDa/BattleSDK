local fp = require("fp.fp")
local fpmath = require("fp.fpmath")

local fp3 = {}

fp3.ZERO = {x = 0, y = 0, z = 0}

function fp3.new(x, y, z)
    return {x = x or 0, y = y or 0, z = z or 0}
end

function fp3.add(a, b)
    return {x = a.x + b.x, y = a.y + b.y, z = a.z + b.z}
end

function fp3.sub(a, b)
    return {x = a.x - b.x, y = a.y - b.y, z = a.z - b.z}
end

function fp3.neg(a)
    return {x = -a.x, y = -a.y, z = -a.z}
end

function fp3.mulScalar(v, s)
    return {x = fp.mul(v.x, s), y = fp.mul(v.y, s), z = fp.mul(v.z, s)}
end

function fp3.divScalar(v, s)
    return {x = fp.div(v.x, s), y = fp.div(v.y, s), z = fp.div(v.z, s)}
end

function fp3.dot(a, b)
    return fp.mul(a.x, b.x) + fp.mul(a.y, b.y) + fp.mul(a.z, b.z)
end

function fp3.cross(a, b)
    return {
        x = fp.mul(a.y, b.z) - fp.mul(a.z, b.y),
        y = fp.mul(a.z, b.x) - fp.mul(a.x, b.z),
        z = fp.mul(a.x, b.y) - fp.mul(a.y, b.x),
    }
end

function fp3.sqrMagnitude(v)
    return fp.mul(v.x, v.x) + fp.mul(v.y, v.y) + fp.mul(v.z, v.z)
end

function fp3.magnitude(v)
    return fpmath.sqrt(fp3.sqrMagnitude(v))
end

function fp3.normalized(v)
    local mag = fp3.magnitude(v)
    if mag == 0 then return fp3.new(0, 0, 0) end
    return fp3.divScalar(v, mag)
end

return fp3
