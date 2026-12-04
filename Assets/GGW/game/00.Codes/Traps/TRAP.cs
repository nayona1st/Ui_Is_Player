using System;
using UnityEngine;

namespace GGW.game._00.Codes.Traps
{
    public abstract class Trap : MonoBehaviour
    {
        [SerializeField] protected bool isRecycle = false;
        private void OnTriggerEnter2D(Collider2D other)
        {   
            OnTrapped(other.gameObject);
            if(!isRecycle)
                Destroy(gameObject);
        }

        public abstract void OnTrapped(GameObject target);
    }
}