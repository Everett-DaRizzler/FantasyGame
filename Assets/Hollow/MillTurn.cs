using UnityEngine;
namespace Hollow
{
    sealed class MillTurn : MonoBehaviour
    {
        void Update(){
            transform.localRotation=Quaternion.Euler(0,90,-Time.time*7.5f);
        }
    }
}
