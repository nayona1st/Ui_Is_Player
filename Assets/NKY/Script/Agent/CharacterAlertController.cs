using System;
using _LumenLib.ModuleSystem;
using DG.Tweening;
using NKY.Script.BT;
using UnityEngine;

namespace NKY.Script.Agent
{
    [RequireComponent(typeof(Animator))]
    public class CharacterAlertController : MonoModule
    {
        [SerializeField] private Vector2 offset;
        [SerializeField] private AnimationClip searchAnimation;
        [SerializeField] private AnimationClip chaseAnimation;
        [SerializeField] private float duration = 0.8f;
        
        private Sequence _sequence;
        private Animator _alertAnimator;

        private void Awake()
        {
            _alertAnimator = GetComponent<Animator>();
        }

        private void Start()
        {
            gameObject.SetActive(false);
        }

        private void Update()
        {
            transform.rotation = Quaternion.LookRotation(Vector3.forward);
            transform.position = (Vector2)Owner.transform.position + offset;
        }

        public void Show(PoliceState type)
        {
            _sequence?.Kill();
            AnimationClip animClip;
            
            switch (type)
            {
                case PoliceState.SEARCH :
                    animClip = searchAnimation;
                    break;
                case PoliceState.CHASE :
                    animClip = chaseAnimation;
                    break;
                default:
                    Hide();
                    return;
            }
            gameObject.SetActive(true);
            _alertAnimator.Play(animClip.name);
            _sequence = DOTween.Sequence();

            _sequence.AppendInterval(animClip.length + duration);
            _sequence.AppendCallback(Hide);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            _sequence?.Kill();
        }
    }
}