using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using DG.Tweening;
using GGW.game._00.Codes;
using GGW.game._00.Codes.Traps;
using NKY.Script.AStar.Grid;
using PSW._01.Code.MapSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NKY.Script.Agent
{
    public class PingEvent : GameEvent
    {
        public Vector2 pingPos;

        public PingEvent(Vector2 pos)
        {
            pingPos = pos;
        }
    }
    public class Player : AbstractAgent, ISlowable, IUseVentable, IHideable
    {
        // 은신처에 들어가 있는 동안 true. CCTV·경찰 시야가 이 값을 보고 감지를 건너뛴다.
        public bool IsHidden { get; set; }

        [SerializeField] private EventChannelSO movePingEvent;
        private Camera _cam;

        protected override void Awake()
        {
            base.Awake();
            _cam = Camera.main;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                !MinimapBlockEditor.BlocksPlayerClick(gameObject.scene, mouse.position.ReadValue()))
            {
                MoveTo();
            }

            if (MoveModule.IsMoving)
            {
                AnimModule.SetAnimParm("MOVE");
            }
            else
            {
                AnimModule.SetAnimParm("IDLE");
            }
        }

        private void MoveTo()
        {
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            Vector2 worldPos = _cam.ScreenToWorldPoint(mousePosition);

            if (MoveModule.SetDestination(worldPos))
            {
                Vector2Int gridPos = PathGridManager.Instance.Grid.WorldToGrid(worldPos);
                Vector2 pingPos = PathGridManager.Instance.Grid.GetNodeByGrid(gridPos).NodeWorldPos;
                movePingEvent.RaiseEvent(new PingEvent(pingPos));
            }
        }

        #region GimicMethot

        public void Slowed(float multiplier, float duration)
        {
            MoveModule.StopMovement();
            float speed = MoveModule.MoveSpeed * (1 - multiplier);
            if (MoveModule.CurrentSpeed < speed)
                return;
            
            Sequence seq = DOTween.Sequence();
            MoveModule.SetSpeed(speed);
            seq.AppendInterval(duration);
            seq.AppendCallback(MoveModule.InitSpeed);
        }
        
        public void UseVent(Transform targetVent)
        {
            MoveModule.StopMovement();
            transform.position = targetVent.position;
        }

        #endregion
    }
}
