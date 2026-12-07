using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using _LumenLib.SoundSystem.Runtime;
using DG.Tweening;
using GGW.game._00.Codes.Traps;
using NKY.Script.BT;
using PSW._01.Code.MapSystem;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        private bool _behaviorEnabledBeforePause;
        private float _animationSpeedBeforePause;

        protected override void Awake()
        {
            base.Awake();
            BehaviorAgent = GetComponent<BehaviorGraphAgent>();
            
            BehaviorAgent.BlackboardReference.GetVariable(
                "ChangeEvent",
                out _changeEvent
            );
        }

        private void OnEnable()
        {
            AlarmEvent.AddListener<AlarmEvent>(Listen);
            MinimapBlockEditor.EditingChanged += HandleMinimapChanged;
            HandleMinimapChanged(gameObject.scene);
        }

        private void OnDisable()
        {
            MinimapBlockEditor.EditingChanged -= HandleMinimapChanged;
            AlarmEvent.RemoveListener<AlarmEvent>(Listen);
            SetMinimapPaused(false);
        }

        private void HandleMinimapChanged(Scene scene)
        {
            if (scene == gameObject.scene)
                SetMinimapPaused(MinimapBlockEditor.IsEditing(scene));
        }

        private void SetMinimapPaused(bool paused)
        {
            if (MoveModule.IsGameStopped == paused) return;
            if (paused)
            {
                MoveModule.GameStop(keepDestination: true);
                _behaviorEnabledBeforePause = BehaviorAgent.enabled;
                _animationSpeedBeforePause = AnimModule.AnimCompo.speed;
                BehaviorAgent.enabled = false;
                AnimModule.AnimCompo.speed = 0f;
            }
            else
            {
                MoveModule.GameStart();
                BehaviorAgent.enabled = _behaviorEnabledBeforePause;
                AnimModule.AnimCompo.speed = _animationSpeedBeforePause;
            }
        }

        public void Listen(AlarmEvent evt)
        {
            if (MoveModule.IsGameStopped) return;
            BehaviorAgent.GetVariable("State",  out BlackboardVariable<PoliceState> state);
            if(state.Value == PoliceState.CATCH || state.Value == PoliceState.CHASE)
                return;
            
            BehaviorAgent.SetVariableValue("State", PoliceState.SEARCH);
            BehaviorAgent.SetVariableValue("SearchPosition", evt.TargetPos);
            _changeEvent.Value.SendEventMessage(PoliceState.SEARCH);
        }

        public void Slowed(float speedMultiplier, float duration)
        {
            if (!MoveModule.IsGameStopped) MoveModule.StopMovement();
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
