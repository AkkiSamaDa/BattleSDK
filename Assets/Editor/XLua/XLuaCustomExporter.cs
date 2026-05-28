using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Animancer;
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using GameUtil;
using HuiwanUnity.Network;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UtilsCustom;
using WebP;
using XLua;
using LuaScriptPlayable = UnityEngine.Playables.ScriptPlayable<LuaPlayableBehaviour>;
using Object = System.Object;
using RecivedMessage = SocketLib.RecivedMessage;

public static class XLuaCustomExporter
{
    /// <summary>
    /// dotween的扩展方法在lua中调用
    /// </summary>
    [LuaCallCSharp]
    [ReflectionUse]
    public static List<Type> lua_call_cs_list = new List<Type>()
    {
        typeof(Object),
        typeof(UnityEngine.Object),
        typeof(Vector2),
        typeof(Vector3),
        typeof(Vector4),
        typeof(Quaternion),
        typeof(Color),
        typeof(Ray),
        typeof(Bounds),
        typeof(Ray2D),
        typeof(Time),
        typeof(GameObject),
        typeof(Component),
        typeof(Behaviour),
        typeof(Transform),
        typeof(Resources),
        typeof(TextAsset),
        typeof(Keyframe),
        typeof(AnimationCurve),
        typeof(AnimationClip),
        typeof(MonoBehaviour),
        typeof(ParticleSystem),
        typeof(ParticleSystem.MainModule),
        typeof(SkinnedMeshRenderer),
        typeof(Renderer),
        typeof(UnityWebRequest),
        typeof(Light),
        typeof(Mathf),
        typeof(List<int>),
        typeof(Action<string>),
        typeof(Action<Sprite>),
        typeof(Debug),
        typeof(InputField),
        typeof(Shader),
        typeof(LODGroup),
        typeof(LOD),

        typeof(DG.Tweening.AutoPlay),
        typeof(DG.Tweening.AxisConstraint),
        typeof(DG.Tweening.Ease),
        typeof(DG.Tweening.LogBehaviour),
        typeof(DG.Tweening.LoopType),
        typeof(DG.Tweening.PathMode),
        typeof(DG.Tweening.PathType),
        typeof(DG.Tweening.RotateMode),
        typeof(DG.Tweening.ScrambleMode),
        typeof(DG.Tweening.TweenType),
        typeof(DG.Tweening.UpdateType),

        typeof(DOTween),
        typeof(DOVirtual),
        typeof(EaseFactory),
        typeof(Tweener),
        typeof(Tween),
        typeof(Sequence),
        typeof(TweenParams),
        typeof(ABSSequentiable),

        typeof(TweenerCore<Vector3, Vector3, VectorOptions>),

        typeof(TweenCallback),
        typeof(TweenExtensions),
        typeof(TweenSettingsExtensions),
        typeof(ShortcutExtensions),
   
        //dotween pro 的功能
        //typeof(DG.Tweening.DOTweenPath),
        //typeof(DG.Tweening.DOTweenVisualManager),

        typeof(UnityEngineObjectExtention),
        typeof(TrailRenderer),
        typeof(ImageConversion),
        typeof(TimerExtensions),

        typeof(UnityEngine.Networking.UnityWebRequestMultimedia),
        typeof(UnityEngine.Networking.DownloadHandlerAudioClip),
#if USE_AUDIO_SDK
        typeof(trtc.ITRTCCloudCallback),
        typeof(trtc.TRTCSwitchRoomConfig),
        typeof(trtc.TRTCAudioFrame),
        typeof(UnityEngine.AI.NavMeshAgent),
        typeof(UnityEngine.AI.NavMesh),
        typeof(UnityEngine.AI.NavMeshPath),
        typeof(Mesh),

        //Playable相关类
        typeof(UnityEngine.Playables.PlayableGraph),
        typeof(UnityEngine.Playables.PlayableOutput),
        typeof(UnityEngine.Playables.AnimationPlayableUtilities),
        typeof(UnityEngine.Animations.AnimationMixerPlayable),
        typeof(UnityEngine.Animations.AnimationClipPlayable),
        typeof(UnityEngine.Animations.AnimationLayerMixerPlayable),
        typeof(PlayableOutputExtensions),
        typeof(PlayableExtensions),
        typeof(PlayableEX),
        typeof(LuaScriptPlayable),
        typeof(Playable),
        typeof(MaterialPropertyBlock),
        typeof(UnityEngine.Rendering.CommandBuffer),
        typeof(UtilsCustom.PhysicsUtil),
        typeof(UtilsCustom.TimeUtil),
        typeof(UtilsCustom.PlayableUtil),
        typeof(LensFlare),
        typeof(Camera),
        typeof(Texture2D),
        typeof(Material),
        typeof(Bloom),
        typeof(DetailPrototype),
        typeof(TerrainData),
        typeof(ComputeBuffer),
        typeof(HuiwanUnity.Network.TcpConnection),
        typeof(Animancer.AnimancerComponent),

        typeof(HWGame.IK.HoldHandIK),
        typeof(HWGame.IK.LookAtController),
#endif

        // webp功能
        typeof(Texture2DExt),
        typeof(NavMeshAgent),
        typeof(NavMesh),
        typeof(NavMeshPath),
        typeof(Mesh),

        //Playable相关类
        typeof(PlayableGraph),
        typeof(PlayableOutput),
        typeof(AnimationPlayableUtilities),
        typeof(AnimationMixerPlayable),
        typeof(AnimationClipPlayable),
        typeof(AnimationLayerMixerPlayable),
        typeof(PlayableOutputExtensions),
        typeof(PlayableExtensions),
        typeof(PlayableGraphExtension),
        typeof(LuaScriptPlayable),
        typeof(Playable),
        typeof(MaterialPropertyBlock),
        typeof(CommandBuffer),
        typeof(OnDemandRendering),
        typeof(PhysicsUtil),
        typeof(UtilsCustom.TimeUtil),
        typeof(PlayableUtil),
        typeof(LensFlare),
        typeof(Camera),
        typeof(Texture2D),
        typeof(Material),
        typeof(Bloom),
        typeof(DetailPrototype),
        typeof(TerrainData),
        typeof(ComputeBuffer),
        typeof(TcpConnection),
        typeof(AnimancerComponent),
    };

    [CSharpCallLua]
    public static List<Type> cs_call_lua_list = new List<Type>()
    {
        typeof(DOGetter<int>),
        typeof(DOSetter<int>),
        typeof(DOGetter<float>),
        typeof(DOSetter<float>),
        typeof(DOGetter<Vector2>),
        typeof(DOSetter<Vector2>),
        typeof(DOGetter<Vector3>),
        typeof(DOSetter<Vector3>),

        typeof(Action),
        typeof(Action<int>),
        typeof(Action<float>),
        typeof(Action<bool, LuaTable>),
        typeof(Action<bool, RecivedMessage>),
        typeof(Action<bool, HuiwanUnity.Network.RecivedMessage>),
        typeof(Action<BaseEventData>),
        typeof(Action<int,int>),
        typeof(Action<GameObject>),
        typeof(Action<Collider>),
        typeof(Action<Collision>),
        typeof(Action<Collider2D>),
        typeof(Action<Collision2D>),
        typeof(Action<string>),
        typeof(Action<Sprite>),
        typeof(Action<ObjectPoolItemKey>),
        typeof(Action<PlayableDirector>),
        typeof(Action<Scene, LoadSceneMode>),
        typeof(Action<PointerEventData>),
        typeof(Action<GameObject, PointerEventData>),

        typeof(Func<LoopUntilTimer, bool>),

        typeof(UnityAction<Vector2>),
        typeof(UnityAction<string>),
        typeof(Comparison<int>),
        typeof(Action<string,int,char>),
        typeof(InputField.OnValidateInput),
#if USE_AUDIO_SDK
        typeof(trtc.ITRTCCloudCallback),
        typeof(trtc.ITRTCAudioFrameCallback),
        typeof(trtc.TRTCSwitchRoomConfig),
        typeof(trtc.TRTCAudioFrame),
#endif
    };

    /// <summary>
    /// 避免ios上li2cpp代码裁剪
    /// </summary>
    /// <typeparam name="Type"></typeparam>
    /// <returns></returns>
    [ReflectionUse]
    public static List<Type> reflection_use = new List<Type>()
    {
        typeof(TrailRenderer),
        typeof(Animator),
        typeof(AnimatorStateInfo),
        typeof(ParticleSystem),
        typeof(ParticleSystem.MainModule),
    };

    [Hotfix]
    public static List<Type> hotfix_list
    {
        get
        {
            var list = new List<Type>();
            List<string> assemblys = new List<string>()
            {
                "GifToTextures", "CodeStageRuntime", "Telepathy", "Animancer", "DynamicBone", "UItimateRuntime", "InkPainter", "Main",
                "Assembly-CSharp"
            };
            foreach (var assemblyName in assemblys)
            {
                var newlist = (from type in Assembly.Load(assemblyName).GetTypes()
                    where type.Namespace == null ||
                          (type.Namespace != "XLua" && !type.Namespace.EndsWith("Editor") &&
                           !type.Namespace.Contains("Gameserver") && !type.Namespace.Contains("Connector")
                           && !type.Namespace.Contains("Head") && !type.Namespace.Contains("Gamecenter") &&
                           !type.Namespace.Contains("Recordconfig") && !type.Namespace.Contains("NWGame") &&
                           !type.Namespace.Contains("Luban") && !type.Namespace.Contains("BXRenderPipeline"))
                    select type).ToList();
                foreach (var type in newlist)
                {
                    // Debug.LogError($"{type.Namespace}.{type.Name}");
                    if (!list.Contains(type))
                    {
                        list.Add(type);
                    }
                }
            }
            return list;
        }
    }

    [CSharpCallLua]
    public static List<Type> cs_call_lua_list_by_property
    {
        get
        {
            var list = new HashSet<Type>();

            var bindingFlags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
            //HashSet<string> assemblys = new HashSet<string>(){"unity.webp", "spine-unity", "GifToTextures", "MeshBakerCore", "CodeStageRuntime", "TinyCSV", "Telepathy", "Animancer", "DynamicBone", "RootMotion", "UItimateRuntime", "InkPainter", "Main", "Assembly-CSharp"};
            HashSet<string> assemblys = new HashSet<string>(){"Main", "Assembly-CSharp"};

            foreach (var assemblyName in assemblys)
            {
                foreach (var type in Assembly.Load(assemblyName).GetTypes())
                {
                    if (type.Namespace != null && (type.Namespace == "XLua" || type.Namespace.EndsWith("Editor")))
                    {
                       
                        continue;
                    }
                    if (type.Namespace != null && (type.Namespace.Contains("Gameserver") || type.Namespace.Contains("Connector")
                           || type.Namespace.Contains("Head") || type.Namespace.Contains("Gamecenter") 
                           || type.Namespace.Contains("Recordconfig") || type.Namespace.Contains("BXRenderPipeline")))
                    {
                        continue;
                    }

                    // Debug.Log(type.Name + " " + type.Namespace);


                    var methods = type.GetMethods(bindingFlags);
                    if (methods != null)
                    {
                        foreach (var method in methods)
                        {
                            var parameters = method.GetParameters();
                            if (parameters != null)
                            {
                                foreach (var parameter in parameters)
                                {
                                    list.Add(parameter.ParameterType);
                                }
                            }
                        }
                    }

                    var fields = type.GetFields(bindingFlags);
                    if (fields != null)
                    {
                        foreach (var field in fields)
                        {
                            list.Add(field.FieldType);
                        }
                    }

                    var properties = type.GetProperties(bindingFlags);
                    if (properties != null)
                    {
                        foreach (var property in properties)
                        {
                            list.Add(property.PropertyType);
                        }
                    }

                    var events = type.GetEvents(bindingFlags);
                    if (events != null)
                    {
                        foreach (var e in events)
                        {
                            list.Add(e.EventHandlerType);
                        }
                    }
                }
            }
            return list.Where(type => CheckIfValidDelegate(type)).ToList();
        }
	}

    private static bool CheckIfValidDelegate(Type type)
    {
        if (!type.IsSubclassOf(typeof(Delegate)))
        {
            return false;
        }

        if (!type.IsGenericType)
        {
            return true;
        }

        if (type.ContainsGenericParameters)
        {
            return false;
        }

        var typeArguments = type.GetGenericArguments();
        if (typeArguments == null)
        {
            return true;
        }

        foreach (var typeArgument in typeArguments)
        {
            if (CheckIfAnonymousType(typeArgument))
            {
                return false;
            }
        }

        return true;
    }

    private static bool CheckIfAnonymousType(Type type)
    {
        // HACK: The only way to detect anonymous types right now.
        return type.Name.StartsWith("<>");
    }


    //黑名单
    [BlackList]
    public static List<List<string>> BlackList = new List<List<string>>()  {
        	//在这里添加
            new List<string>(){"UnityEngine.Light", "shadowRadius"},
            new List<string>(){"UnityEngine.Light", "SetLightDirty"},
            new List<string>(){"UnityEngine.Light", "shadowAngle"},
            new List<string>(){"UnityEngine.Light", "shadowAngle"},
            new List<string>() {"UnityEngine.Playables.PlayableGraph", "GetEditorName"},
            new List<string>(){ "UnityEngine.TerrainData", "GetClampedDetailPatches", "System.Single"},
            new List<string>(){ "UnityEngine.TerrainData", "SetTerrainLayersRegisterUndo", "UnityEngine.TerrainLayer[]", "System.String"},
            new List<string>(){ "Animancer.AnimancerComponent", "InitialUpdateMode" },
            new List<string>(){ "Animancer.AnimancerComponent", "DefaultFadeDurationNamespace" },
            new List<string>(){ "Animancer.AnimancerComponent", "DefaultFadeDurationClass" },
            new List<string>(){ "Animancer.AnimancerComponent", "AnimancerPlayable" },
            new List<string>(){ "Animancer.AnimancerComponent", "_AllInstances" },
            new List<string>(){ "Animancer.AnimancerComponent", "RegisterInstance" },
            new List<string>(){ "Animancer.AnimancerComponent", "ShouldStayAlive" },
            new List<string>(){ "Animancer.AnimancerComponent", "_NextGraphName" },
            new List<string>(){ "Animancer.AnimancerComponent", "ToString" },
            new List<string>(){ "Animancer.AnimancerComponent", "IsPlaying", "Animancer.AnimancerState" },
            new List<string>(){ "Animancer.AnimancerComponent", "Stop", "Animancer.AnimancerState" },
            new List<string>(){ "Animancer.AnimancerComponent", "HasChangedToOrFromAnimatePhysics", "UnityEntine.AnimatorUpdateMode", "UnityEngine.AnimatorUpdateMode" },
    };
}
