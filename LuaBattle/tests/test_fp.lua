package.path = package.path .. ";../?.lua"

local fp = require("fp.fp")
local fp3 = require("fp.fp3")
local fpmath = require("fp.fpmath")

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

print("=== fp tests ===")

check("fromInt(1) == ONE", fp.fromInt(1) == fp.ONE)
check("fromInt(0) == ZERO", fp.fromInt(0) == fp.ZERO)
check("fromInt(-1) == NEG_ONE", fp.fromInt(-1) == fp.NEG_ONE)

check("add: 1+1=2", fp.fromInt(1) + fp.fromInt(1) == fp.fromInt(2))
check("sub: 3-1=2", fp.fromInt(3) - fp.fromInt(1) == fp.fromInt(2))
check("neg: -5", fp.neg(fp.fromInt(5)) == fp.fromInt(-5))

check("mul: 3*4=12", fp.mul(fp.fromInt(3), fp.fromInt(4)) == fp.fromInt(12))
check("mul: 2*0.5=1", fp.mul(fp.fromInt(2), fp.HALF) == fp.ONE)
check("mul: -3*4=-12", fp.mul(fp.fromInt(-3), fp.fromInt(4)) == fp.fromInt(-12))
check("mul: -3*-4=12", fp.mul(fp.fromInt(-3), fp.fromInt(-4)) == fp.fromInt(12))

check("div: 10/2=5", fp.div(fp.fromInt(10), fp.fromInt(2)) == fp.fromInt(5))
check("div: 1/2=0.5", fp.div(fp.ONE, fp.fromInt(2)) == fp.HALF)
check("div: -6/3=-2", fp.div(fp.fromInt(-6), fp.fromInt(3)) == fp.fromInt(-2))

check("toInt: 5", fp.toInt(fp.fromInt(5)) == 5)
check("toInt: -3", fp.toInt(fp.fromInt(-3)) == -3)

local f = fp.fromFloat(1.5)
local diff = math.abs(fp.toFloat(f) - 1.5)
check("fromFloat(1.5) round-trip", diff < 0.0001)

print("=== fpmath tests ===")

check("abs(-5)=5", fpmath.abs(fp.fromInt(-5)) == fp.fromInt(5))
check("abs(3)=3", fpmath.abs(fp.fromInt(3)) == fp.fromInt(3))
check("min(3,7)=3", fpmath.min(fp.fromInt(3), fp.fromInt(7)) == fp.fromInt(3))
check("max(3,7)=7", fpmath.max(fp.fromInt(3), fp.fromInt(7)) == fp.fromInt(7))
check("clamp(10,0,5)=5", fpmath.clamp(fp.fromInt(10), fp.ZERO, fp.fromInt(5)) == fp.fromInt(5))

local sqrtResult = fpmath.sqrt(fp.fromInt(4))
local sqrtDiff = math.abs(fp.toFloat(sqrtResult) - 2.0)
check("sqrt(4)~=2", sqrtDiff < 0.01)

print("=== fp3 tests ===")

local a = fp3.new(fp.fromInt(1), fp.fromInt(2), fp.fromInt(3))
local b = fp3.new(fp.fromInt(4), fp.fromInt(5), fp.fromInt(6))
local sum = fp3.add(a, b)
check("fp3.add x", sum.x == fp.fromInt(5))
check("fp3.add y", sum.y == fp.fromInt(7))
check("fp3.add z", sum.z == fp.fromInt(9))

local scaled = fp3.mulScalar(a, fp.fromInt(2))
check("fp3.mulScalar x", scaled.x == fp.fromInt(2))
check("fp3.mulScalar y", scaled.y == fp.fromInt(4))

local mag = fp3.magnitude(fp3.new(fp.fromInt(3), fp.fromInt(4), fp.ZERO))
local magDiff = math.abs(fp.toFloat(mag) - 5.0)
check("fp3.magnitude(3,4,0)~=5", magDiff < 0.01)

print(string.format("\n=== Results: %d passed, %d failed ===", passed, failed))
if failed > 0 then os.exit(1) end
