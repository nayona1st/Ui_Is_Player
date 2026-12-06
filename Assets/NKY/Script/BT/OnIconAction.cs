using System;
using _LumenLib.ModuleSystem;
using NKY.Script.Agent;
using NKY.Script.BT;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "OnIcon", story: "[Self] print Icon [Type]", category: "Action", id: "865626130f5e4b8cbd1c68fe9dc712d1")]
public partial class OnIconAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<PoliceState> Type;

    private ModuleOwner _owner;
    private CharacterAlertController _alertController;

    protected override Status OnStart()
    {
        if(Self.Value == null)
            return Status.Failure;
        if(!Self.Value.TryGetComponent(out _owner))
            return Status.Failure;
        
        _alertController = _owner.GetModule<CharacterAlertController>();
        
        if(_alertController == null)
            return Status.Failure;
        
        _alertController.Show(Type);
        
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

