using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using GGW.game._00.Codes.Traps;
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

        private bool _hasGem;

        private void OnEnable()
        {
            if (getGemEvent != null)
                getGemEvent.AddListener<GemEvent>(OnGemCollected);
        }

        private void OnDisable()
        {
            if (getGemEvent != null)
                getGemEvent.RemoveListener<GemEvent>(OnGemCollected);
        }

        public override bool OnTrapped(GameObject target)
        {
            if (!_hasGem || exitEvent == null)
                return false;

            _hasGem = false;
            exitEvent.RaiseEvent(new ExitEvent());
            return true;
        }

        private void OnGemCollected(GemEvent evt)
        {
            _hasGem = true;
        }
    }
}
