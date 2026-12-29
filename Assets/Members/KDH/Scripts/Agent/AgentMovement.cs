using UnityEngine;

namespace KDH.Agent
{
    public class AgentMovement : MonoBehaviour
    {
        private Rigidbody2D _rbCompo;

        [SerializeField] private float speed;

        public void Init(Rigidbody2D rbCompo)
        {
            _rbCompo = rbCompo;
        }

        public void Move()
        {
            //_rbCompo.linearVelocityX = 
        }
    }
}
