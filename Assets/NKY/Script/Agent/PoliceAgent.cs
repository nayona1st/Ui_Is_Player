using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using _LumenLib.SoundSystem.Runtime;
using DG.Tweening;
using GGW.game._00.Codes.Traps;
using NKY.Script.BT;
using Unity.Behavior;
using UnityEngine;

namespace NKY.Script.Agent
{
    public class PoliceAgent : AbstractAgent, IListenAlarmable, ISlowable
    {
        [field:SerializeField] public EventChannelSO AlarmEvent { get; private set; }
        [field:SerializeField] public LayerMask TargetLayer { get; private set; }
        [field:SerializeField] public EventChannelSO CatchEvent { get; private set; }
        [field:SerializeField] public SoundClipSO SearchSound { get; private set; }
        [field:SerializeField] public SoundClipSO ChaseSound { get; private set; }
        
        public BehaviorGraphAgent BehaviorAgent {get; private set;}
        
        private BlackboardVariable<ChangeStateEvent> _changeEvent;

        protected override void Awake()
        {
            base.Awake();
            BehaviorAgent = GetComponent<BehaviorGraphAgent>();
            
            AlarmEvent.AddListener<AlarmEvent>(Listen);
            
            BehaviorAgent.BlackboardReference.GetVariable(
                "ChangeEvent",
                out _changeEvent
            );
        }

        public void Listen(AlarmEvent evt)
        {
            BehaviorAgent.GetVariable("State",  out BlackboardVariable<PoliceState> state);
            if(state.Value == PoliceState.CATCH || state.Value == PoliceState.CHASE)
                return;
            
            BehaviorAgent.SetVariableValue("State", PoliceState.SEARCH);
            BehaviorAgent.SetVariableValue("SearchPosition", evt.TargetPos);
            _changeEvent.Value.SendEventMessage(PoliceState.SEARCH);
        }

        public void Slowed(float speedMultiplier, float duration)
        {
            MoveModule.StopMovement();
            float speed = MoveModule.MoveSpeed * (1 - speedMultiplier);
            if (MoveModule.CurrentSpeed < speed)
                return;
            
            Sequence seq = DOTween.Sequence();
            MoveModule.SetSpeed(speed);
            seq.AppendInterval(duration);
            seq.AppendCallback(MoveModule.InitSpeed);
        }
    }
}