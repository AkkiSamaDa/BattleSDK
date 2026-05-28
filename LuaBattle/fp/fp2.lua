local fp = require("fp.fp")
local fpmath = require("fp.fpmath")

local fp2 = {}

fp2.ZERO = {x = 0, y = 0}

function fp2.new(x, y)
    return {x = x or 0, y = y or 0}
end

function fp2.add(a, b)
    return {x = a.x + b.x, y = a.y + b.y}
end

function fp2.sub(a, b)
    return {x = a.x - b.x, y = a.y - b.y}
end

function fp2.neg(a)
    return {x = -a.x, y = -a.y}
end

function fp2.mulScalar(v, s)
    return {x = fp.mul(v.x, s), y = fp.mul(v.y, s)}
end

function fp2.divScalar(v, s)
    return {x = fp.div(v.x, s), y = fp.div(v.y, s)}
end

function fp2.dot(a, b)
    return fp.mul(a.x, b.x) + fp.mul(a.y, b.y)
end

function fp2.sqrMagnitude(v)
    return fp.mul(v.x, v.x) + fp.mul(v.y, v.y)
end

function fp2.magnitude(v)
    return fpmath.sqrt(fp2.sqrMagnitude(v))
end

function fp2.normalized(v)
    local mag = fp2.magnitude(v)
    if mag == 0 then return {x = 0, y = 0} end
    return fp2.divScalar(v, mag)
end

return fp2
