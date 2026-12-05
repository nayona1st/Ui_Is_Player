using System;
using _LumenLib.CoreSystem.EventChannelSystem.Runtime;
using DG.Tweening;
using NKY.Script.Agent;
using UnityEngine;

namespace NKY.Script
{
    public class MovePing : MonoBehaviour
    {
        [SerializeField] private EventChannelSO movePingEvent;
        [SerializeField] private GameObject pingPrefab;
        [SerializeField] private float pingInterval;
        
        private GameObject _currentPing;
        
        private Sequence _sequence;

        private void Awake()
        {
            movePingEvent.AddListener<PingEvent>(MovePingPoint);
        }
        
        private void OnDestroy()
        {
            movePingEvent.RemoveListener<PingEvent>(MovePingPoint);
            _sequence?.Kill();
        }

        private void MovePingPoint(PingEvent pingEvent)
        {
            _sequence?.Kill();
            
            DestroyPing();

            _currentPing = Instantiate(pingPrefab, transform);
            _currentPing.transform.position = pingEvent.pingPos;
            _currentPing.SetActive(true);
            
            _sequence = DOTween.Sequence();

            _sequence.AppendInterval(pingInterval);
            _sequence.AppendCallback(DestroyPing);
        }

        private void DestroyPing()
        {
            if (_currentPing == null)
                return;
            
            _currentPing.SetActive(false);
            Destroy(_currentPing);
            _currentPing = null;
        }
    }
}