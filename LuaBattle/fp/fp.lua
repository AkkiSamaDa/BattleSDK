local fp = {}

local SHIFT = 32
local ONE = 1 << SHIFT
local MASK_LO = 0xFFFFFFFF

fp.SHIFT = SHIFT
fp.ONE = ONE
fp.ZERO = 0
fp.HALF = ONE >> 1
fp.NEG_ONE = -ONE
fp.MAX = math.maxinteger
fp.MIN = math.mininteger

function fp.fromInt(n)
    return n << SHIFT
end

function fp.fromFloat(f)
    return math.floor(f * ONE + 0.5)
end

function fp.toFloat(a)
    return a / ONE
end

function fp.toInt(a)
    return a // ONE
end

function fp.add(a, b)
    return a + b
end

function fp.sub(a, b)
    return a - b
end

function fp.neg(a)
    return -a
end

function fp.mul(a, b)
    local sign = 1
    if a < 0 then a = -a; sign = -sign end
    if b < 0 then b = -b; sign = -sign end

    local a_hi = a >> SHIFT
    local a_lo = a & MASK_LO
    local b_hi = b >> SHIFT
    local b_lo = b & MASK_LO

    local result = a_hi * b_hi * ONE
                 + a_hi * b_lo
                 + a_lo * b_hi
                 + ((a_lo * b_lo) >> SHIFT)

    return sign < 0 and -result or result
end

function fp.div(a, b)
    if b == 0 then error("fp.div: division by zero") end
    local result = math.floor(a / b * ONE)
    return result
end

function fp.mod(a, b)
    return a % b
end

function fp.eq(a, b) return a == b end
function fp.lt(a, b) return a < b end
function fp.le(a, b) return a <= b end
function fp.gt(a, b) return a > b end
function fp.ge(a, b) return a >= b end

return fp
