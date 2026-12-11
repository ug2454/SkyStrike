using System.Collections.Generic;
using UnityEngine;

namespace SkyStrike.Combat
{
    /// <summary>
    /// Ejected hot decoy flare that distracts incoming heat-seeking missiles.
    /// </summary>
    public class CountermeasureFlare : MonoBehaviour
    {
        public static readonly List<CountermeasureFlare> ActiveFlares = new List<CountermeasureFlare>();

        private Vector3 _velocity;
        private float _age;
        private const float Lifetime = 4.0f;

        public void Eject(Vector3 velocity)
        {
            _velocity = velocity;
            ActiveFlares.Add(this);
        }

        private void OnDestroy()
        {
            ActiveFlares.Remove(this);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            _velocity += Vector3.down * (14f * Time.deltaTime);
            _velocity *= 1f - Time.deltaTime * 0.65f;
            transform.position += _velocity * Time.deltaTime;
        }
    }
}
