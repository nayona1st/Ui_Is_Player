using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using GGW.game._00.Codes.Traps;
using NKY.Script.Agent;
using UnityEngine;

namespace NKY.Script
{
    public class ExitEvent : GameEvent
    {
        
    }
    public class Exit : Trap
    {
        [SerializeField] private EventChannelSO exitEvent;
        public override void OnTrapped(GameObject target)
        {
            exitEvent.RaiseEvent(new ExitEvent());
        }
    }
}