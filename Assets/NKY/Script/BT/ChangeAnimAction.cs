using System;
using _LumenLib.ModuleSystem;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using NKY.Script.Agent;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "ChangeAnim", story: "[Self] Change Anim [AnimData]", category: "Action", id: "1a589170e649d0ce1211b734c263a79c")]
public partial class ChangeAnimAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<string> AnimData;
    
    private ModuleOwner _owner;
    private AnimationModule _animModule;

    protected override Status OnStart()
    {
        _owner = Self.Value.GetComponent<ModuleOwner>();
        if(_owner == null)
            return Status.Failure;
        
        _animModule = _owner.GetModule<AnimationModule>();
        if(_animModule == null)
            return Status.Failure;
        
        _animModule.SetAnimParm(AnimData.Value);
        
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

