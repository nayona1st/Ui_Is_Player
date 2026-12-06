using System;
using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using DG.Tweening;
using NKY.Script.Manager;
using UnityEngine;

namespace NKY.Script
{
    public class GameOverEvt : GameEvent
    {
        
    }
    public class CatchDirection : MonoBehaviour
    {
        [Header("event")]
        [SerializeField] private EventChannelSO catchEvent;
        [SerializeField] private EventChannelSO gameOverEvent;
        
        [Header("연출용")]
        [field:SerializeField] public GameObject SmokePrefab { get; private set; }
        [field:SerializeField] public GameObject CatchPrefab { get; private set; }
        
        private bool _isPlaying;
        private float _smokeDuration;
        private float _catchDuration;

        private void Awake()
        {
            _smokeDuration = GetClipLength(SmokePrefab, "SmokeAnim");   // 클립 이름은 실제 이름으로
            _catchDuration = GetClipLength(CatchPrefab, "CatchAnim");
            catchEvent.AddListener<CatchEvt>(Direction);
        }

        private void OnDestroy()
        {
            catchEvent.RemoveListener<CatchEvt>(Direction);
        }
        
        private float GetClipLength(GameObject prefab, string clipName)
        {
            var animator = prefab.GetComponentInChildren<Animator>();
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == clipName) return clip.length;
            return 0f; // 못 찾았을 때 처리는 직접 정하세요
        }
        
        private void Direction(CatchEvt obj)
        {
            if (_isPlaying) return; // 중복 이벤트 방지
            _isPlaying = true;

            Vector3 pos = (obj.CatchTarget.transform.position + obj.Self.transform.position) * 0.5f;
            
            obj.Self.SetActive(false);
            obj.CatchTarget.SetActive(false);
            
            GameObject smoke = null;
            GameObject catchDir = null;

            Sequence seq = DOTween.Sequence().SetLink(gameObject);

            seq.AppendCallback(() => smoke = Instantiate(SmokePrefab, pos, Quaternion.identity));
            seq.AppendInterval(_smokeDuration);
            seq.AppendCallback(() =>
            {
                if (smoke != null) Destroy(smoke);
                catchDir = Instantiate(CatchPrefab, pos, obj.Self.transform.rotation);
            });
            seq.AppendInterval(_catchDuration);
            seq.OnComplete(() =>
            {
                // 게임오버 팝업
                gameOverEvent?.RaiseEvent(new GameOverEvt());
            });
        }
    }
}