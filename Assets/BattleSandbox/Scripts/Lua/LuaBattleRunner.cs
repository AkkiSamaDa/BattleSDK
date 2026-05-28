using System.IO;
using UnityEngine;
using XLua;

namespace BattleSandbox.Lua
{
    public sealed class LuaBattleRunner : MonoBehaviour
    {
        private LuaEnv _luaEnv;
        private LuaTable _session;
        private System.Action<float> _updateFn;

        private void Start()
        {
            _luaEnv = new LuaEnv();
            _luaEnv.AddLoader(LuaBattleLoader);

            _luaEnv.DoString(@"
                local BattleWorld = require('core.BattleWorld')
                local SystemGroup = require('core.SystemGroup')
                local fp = require('fp.fp')
                local fp3 = require('fp.fp3')
                local MoveCommandSystem = require('movement.MoveCommandSystem')
                local MoveSystem = require('movement.MoveSystem')
                local DamageApplySystem = require('combat.attribute.DamageApplySystem')
                local DeathSystem = require('combat.attribute.DeathSystem')
                local SkillCastSystem = require('combat.skill.SkillCastSystem')
                local SkillPhaseSystem = require('combat.skill.SkillPhaseSystem')
                local CooldownSystem = require('combat.skill.CooldownSystem')
                local DefaultExecutor = require('combat.skill.DefaultSkillEffectExecutor')
                local HitDetectSystem = require('combat.hitbox.HitDetectSystem')
                local HitboxLifetimeSystem = require('combat.hitbox.HitboxLifetimeSystem')
                local BuffApplySystem = require('combat.buff.BuffApplySystem')
                local BuffTickSystem = require('combat.buff.BuffTickSystem')
                local LocalSyncModule = require('sync.LocalSyncModule')

                local world = BattleWorld.new({tickRate = 20})
                local executor = DefaultExecutor.new()

                local moveGroup = SystemGroup.new('Movement')
                moveGroup:addSystem(MoveCommandSystem.new())
                moveGroup:addSystem(MoveSystem.new())

                local skillGroup = SystemGroup.new('Skill')
                skillGroup:addSystem(SkillCastSystem.new())
                skillGroup:addSystem(SkillPhaseSystem.new(nil, executor))
                skillGroup:addSystem(CooldownSystem.new())

                local hitboxGroup = SystemGroup.new('Hitbox')
                hitboxGroup:addSystem(HitboxLifetimeSystem.new())
                hitboxGroup:addSystem(HitDetectSystem.new())

                local damageGroup = SystemGroup.new('Damage')
                damageGroup:addSystem(DamageApplySystem.new())
                damageGroup:addSystem(DeathSystem.new())

                local buffGroup = SystemGroup.new('Buff')
                buffGroup:addSystem(BuffApplySystem.new())
                buffGroup:addSystem(BuffTickSystem.new())

                world:addGroup(moveGroup)
                world:addGroup(skillGroup)
                world:addGroup(hitboxGroup)
                world:addGroup(damageGroup)
                world:addGroup(buffGroup)

                -- Spawn player
                local store = world.store
                local id = store:createEntity()
                store:addComponent(id, 'EntityIdentity', {entityId = 1, campId = 1})
                store:addComponent(id, 'Transform', {position = fp3.new(0,0,0), prevPosition = fp3.new(0,0,0)})
                store:addComponent(id, 'Velocity', {value = fp3.new(0,0,0)})
                store:addComponent(id, 'Attribute', {maxHp = fp.fromInt(100), hp = fp.fromInt(100), shield = fp.ZERO})
                store:addComponent(id, 'LifeState', {value = 0})
                store:addComponent(id, 'SkillState', {phase = 0, activeSkillId = 0, phaseTimer = fp.ZERO, cooldowns = {}})

                -- Spawn enemy
                local eid = store:createEntity()
                store:addComponent(eid, 'EntityIdentity', {entityId = 2, campId = 2})
                store:addComponent(eid, 'Transform', {position = fp3.new(fp.fromInt(3), 0, 0), prevPosition = fp3.new(0,0,0)})
                store:addComponent(eid, 'Velocity', {value = fp3.new(0,0,0)})
                store:addComponent(eid, 'Attribute', {maxHp = fp.fromInt(50), hp = fp.fromInt(50), shield = fp.ZERO})
                store:addComponent(eid, 'LifeState', {value = 0})

                local sync = LocalSyncModule.new(world, nil, nil, 20)

                _G._battleWorld = world
                _G._battleSync = sync
                _G._battleStore = store
                _G._fp = fp

                print('[LuaBattle] Initialized: player(1) + enemy(2)')
            ", "LuaBattleInit");

            Debug.Log("[LuaBattleRunner] Lua battle world initialized");
        }

        private void Update()
        {
            if (_luaEnv == null) return;
            _luaEnv.DoString(string.Format(
                "_battleSync:update({0})", Time.deltaTime), "LuaBattleUpdate");
            _luaEnv.Tick();
        }

        private void OnDestroy()
        {
            if (_luaEnv != null)
            {
                _luaEnv.DoString("if _battleWorld then _battleWorld:dispose() end", "LuaBattleDispose");
                _luaEnv.Dispose();
                _luaEnv = null;
            }
        }

        private static byte[] LuaBattleLoader(ref string filepath)
        {
            string luaRoot = Path.Combine(Application.dataPath, "../LuaBattle");
            string fullPath = Path.Combine(luaRoot, filepath.Replace('.', '/') + ".lua");
            if (File.Exists(fullPath))
                return File.ReadAllBytes(fullPath);
            return null;
        }
    }
}
