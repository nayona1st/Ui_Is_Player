using System;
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
        [SerializeField] private EventChannelSO getGemEvent;

        private bool _isClearble;

        private void Awake()
        {
            getGemEvent.AddListener<ExitEvent>(GetGem);
        }

        public override bool OnTrapped(GameObject target)
        {
            if (_isClearble)
            {
                exitEvent.RaiseEvent(new ExitEvent());
                return true;
            }

            return false;
        }

        public void GetGem(ExitEvent evt)
        {
            _isClearble = true;
        }
    }
}