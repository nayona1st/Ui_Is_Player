using NKY.Script.BT;
using System;
using _LumenLib.ServiceLocator;
using _LumenLib.SoundSystem.Runtime;
using NKY.Script.Agent;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "PlayStateSound", story: "[Self] Play [State] Sound", category: "Action", id: "4660da78570e4a35e926a990a3ed336d")]
public partial class PlayStateSoundAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<PoliceState> State;
    
    PoliceAgent _policeAgent;

    protected override Status OnStart()
    {
        if(Self.Value == null)
            return Status.Failure;

        if (!Self.Value.TryGetComponent(out _policeAgent))
            return Status.Failure;

        IAudioService audioService = ServiceLocator.Get<IAudioService>();
        switch (State.Value)
        {
            case PoliceState.CHASE :
                audioService?.PlaySfx(_policeAgent.ChaseSound);
                break;
            case PoliceState.SEARCH :
                audioService?.PlaySfx(_policeAgent.SearchSound);
                break;
        }
        
        return Status.Success;
    }

    protected override Status OnUpdate()
    {
        return Status.Success;
    }

    protected override void OnEnd()
    {
    }
}

