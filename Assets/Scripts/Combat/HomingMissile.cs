using System.Collections.Generic;
using UnityEngine;

namespace SkyStrike.Combat
{
    /// <summary>
    /// Heat-seeking Air-to-Air Missile with lead pursuit, smoke trail, flare distraction,
    /// and proximity fuse detonation.
    /// </summary>
    public class HomingMissile : MonoBehaviour
    {
        public static readonly List<HomingMissile> ActiveMissiles = new List<HomingMissile>();

        public float speed = 340f;
        public float turnRateDeg = 135f;
        public float damage = 75f;
        public float proximityRadius = 11f;
        public float lifetime = 9f;

        public AircraftHealth Owner { get; private set; }
        public AircraftHealth Target { get; private set; }

        private Transform _decoyFlare;
        private float _age;

        public void Launch(AircraftHealth owner, AircraftHealth target, Vector3 initialVelocity)
        {
            Owner = owner;
            Target = target;
            speed = Mathf.Max(speed, initialVelocity.magnitude + 130f);
            ActiveMissiles.Add(this);
        }

        private void OnDestroy()
        {
            ActiveMissiles.Remove(this);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                AircraftHealth.SpawnExplosionVFX(transform.position);
                Destroy(gameObject);
                return;
            }

            // Check if a nearby Countermeasure Flare distracts this missile
            if (_decoyFlare == null && Target != null)
            {
                foreach (CountermeasureFlare flare in CountermeasureFlare.ActiveFlares)
                {
                    if (flare != null && Vector3.Distance(transform.position, flare.transform.position) < 160f)
                    {
                        _decoyFlare = flare.transform;
                        break;
                    }
                }
            }

            Transform track = _decoyFlare != null ? _decoyFlare : (Target != null && Target.IsAlive ? Target.transform : null);
            if (track != null)
            {
                Vector3 toTarget = (track.position - transform.position).normalized;
                Quaternion desired = Quaternion.LookRotation(toTarget);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnRateDeg * Time.deltaTime);
            }

            transform.position += transform.forward * (speed * Time.deltaTime);

            // Proximity detonation on target
            if (_decoyFlare == null && Target != null && Target.IsAlive)
            {
                if (Vector3.Distance(transform.position, Target.transform.position) <= proximityRadius)
                {
                    Target.TakeDamage(damage, Owner);
                    AircraftHealth.SpawnExplosionVFX(transform.position);
                    Destroy(gameObject);
                }
            }
        }
    }
}
