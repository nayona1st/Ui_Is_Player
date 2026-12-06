using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using GGW.game._00.Codes.Traps;
using UnityEngine;

namespace NKY.Script
{
    public class GemEvent : GameEvent
    {
        
    }
    public class Gem : Trap
    {
        [SerializeField] private EventChannelSO getGemEvent;
        public override bool OnTrapped(GameObject target)
        {
            getGemEvent.RaiseEvent(new GemEvent());
            return true;
        }
    }
}