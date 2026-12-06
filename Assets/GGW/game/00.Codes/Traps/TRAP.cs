using System;
using UnityEngine;

namespace GGW.game._00.Codes.Traps
{
    public abstract class Trap : MonoBehaviour
    {
        [SerializeField] protected LayerMask layerMask;
        [SerializeField] protected bool isRecycle = false;
        protected virtual void OnTriggerEnter2D(Collider2D other)
        {   
            if((layerMask.value & (1 << other.gameObject.layer)) == 0) 
                return;

            if (OnTrapped(other.gameObject))
            {
                if(!isRecycle)
                    Destroy(gameObject);
            }
        }

        public abstract bool OnTrapped(GameObject target);
    }
}