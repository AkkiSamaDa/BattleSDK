local fp = require("fp.fp")

local fpmath = {}

function fpmath.abs(a)
    return a < 0 and -a or a
end

function fpmath.sign(a)
    if a > 0 then return fp.ONE
    elseif a < 0 then return fp.NEG_ONE
    else return fp.ZERO end
end

function fpmath.min(a, b)
    return a < b and a or b
end

function fpmath.max(a, b)
    return a > b and a or b
end

function fpmath.clamp(v, lo, hi)
    if v < lo then return lo end
    if v > hi then return hi end
    return v
end

function fpmath.clamp01(v)
    return fpmath.clamp(v, fp.ZERO, fp.ONE)
end

function fpmath.floor(a)
    return a & ~0xFFFFFFFF
end

function fpmath.ceil(a)
    local f = a & 0xFFFFFFFF
    if f == 0 then return a end
    return (a & ~0xFFFFFFFF) + fp.ONE
end

function fpmath.sqrt(a)
    if a <= 0 then return fp.ZERO end
    local f = math.sqrt(fp.toFloat(a))
    local estimate = fp.fromFloat(f)
    for _ = 1, 4 do
        if estimate == 0 then break end
        estimate = (estimate + fp.div(a, estimate)) >> 1
    end
    return estimate
end

function fpmath.lerp(a, b, t)
    return a + fp.mul(b - a, t)
end

return fpmath
