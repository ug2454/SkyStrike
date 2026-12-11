using System.Collections.Generic;
using UnityEngine;

namespace SkyStrike.Combat
{
    /// <summary>
    /// Manages twin autocannons, heat-seeking missiles with lock-on tone,
    /// dynamic ballistic lead calculation, and countermeasure flares.
    /// </summary>
    public class FighterWeapons : MonoBehaviour
    {
        [Header("Hardpoints & Prefabs")]
        public Transform[] gunMuzzles;
        public Transform[] missilePylons;
        public Transform flareDispenser;
        public GameObject tracerPrefab;
        public GameObject missilePrefab;
        public GameObject flarePrefab;

        [Header("Weapon Specs")]
        public float gunFireRate = 13f;
        public float bulletSpeed = 520f;
        public float bulletDamage = 15f;
        public int maxMissiles = 8;
        public int maxFlares = 12;
        public float lockRange = 1800f;
        public float lockConeAngle = 32f;
        public float lockDuration = 1.25f;

        [Header("Combat Audio")]
        public AudioClip cannonClip;
        public AudioClip lockChirpClip;
        public AudioClip lockedToneClip;
        public AudioClip missileLaunchClip;
        public AudioClip flarePopClip;
        public AudioClip missileWarningClip;

        public int MissilesRemaining { get; private set; }
        public int FlaresRemaining { get; private set; }
        public AircraftHealth LockedTarget { get; private set; }
        public float LockProgress { get; private set; }
        public bool IsMissileLocked => LockedTarget != null && LockProgress >= 1f;
        public bool IncomingMissileAlert { get; private set; }
        public Vector3 LeadPoint { get; private set; }

        private AircraftHealth _health;
        private Rigidbody _rb;
        private float _gunCooldown;
        private float _missileCooldown;
        private float _flareCooldown;
        private float _lockToneTimer;
        private float _rwrTimer;
        private int _muzzleIndex;
        private int _pylonIndex;

        private void Awake()
        {
            _health = GetComponent<AircraftHealth>();
            _rb = GetComponent<Rigidbody>();
            Rearm();
        }

        public void Rearm()
        {
            MissilesRemaining = maxMissiles;
            FlaresRemaining = maxFlares;
        }

        private void Update()
        {
            if (_health == null || !_health.IsAlive) return;

            _gunCooldown -= Time.deltaTime;
            _missileCooldown -= Time.deltaTime;
            _flareCooldown -= Time.deltaTime;

            if (_health.team == Team.Player)
            {
                UpdatePlayerTargetLock();
                CheckIncomingMissiles();
                ReadPlayerWeaponInput();
            }
        }

        private void ReadPlayerWeaponInput()
        {
            if (Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0))
            {
                FireCannon();
            }
            if (Input.GetKeyDown(KeyCode.M) || Input.GetMouseButtonDown(1))
            {
                FireMissile(LockedTarget);
            }
            if (Input.GetKeyDown(KeyCode.F))
            {
                DeployFlare();
            }
        }

        public void FireCannon()
        {
            if (_gunCooldown > 0f || tracerPrefab == null) return;
            _gunCooldown = 1f / gunFireRate;

            Transform muzzle = (gunMuzzles != null && gunMuzzles.Length > 0)
                ? gunMuzzles[_muzzleIndex++ % gunMuzzles.Length]
                : transform;

            GameObject go = Instantiate(tracerPrefab, muzzle.position, muzzle.rotation);
            TracerBullet bullet = go.GetComponent<TracerBullet>();
            Vector3 jetVel = _rb != null ? _rb.linearVelocity : Vector3.zero;
            Vector3 spread = (transform.right * Random.Range(-0.008f, 0.008f) + transform.up * Random.Range(-0.008f, 0.008f));
            bullet.Launch((transform.forward + spread).normalized * bulletSpeed + jetVel, _health, bulletDamage);

            if (cannonClip != null && _health.team == Team.Player)
            {
                AudioSource.PlayClipAtPoint(cannonClip, muzzle.position, 0.52f);
            }
        }

        public bool FireMissile(AircraftHealth target)
        {
            if (_missileCooldown > 0f || MissilesRemaining <= 0 || missilePrefab == null) return false;
            if (_health.team == Team.Player && !IsMissileLocked) return false;

            _missileCooldown = 1.1f;
            MissilesRemaining--;

            Transform pylon = (missilePylons != null && missilePylons.Length > 0)
                ? missilePylons[_pylonIndex++ % missilePylons.Length]
                : transform;

            GameObject go = Instantiate(missilePrefab, pylon.position, transform.rotation);
            HomingMissile missile = go.GetComponent<HomingMissile>();
            Vector3 jetVel = _rb != null ? _rb.linearVelocity : transform.forward * 100f;
            missile.Launch(_health, target, jetVel);

            if (missileLaunchClip != null)
            {
                AudioSource.PlayClipAtPoint(missileLaunchClip, pylon.position, _health.team == Team.Player ? 0.85f : 0.45f);
            }
            return true;
        }

        public void DeployFlare()
        {
            if (_flareCooldown > 0f || FlaresRemaining <= 0 || flarePrefab == null) return;
            _flareCooldown = 0.45f;
            FlaresRemaining--;

            Vector3 spawnPos = flareDispenser != null ? flareDispenser.position : transform.position - transform.forward * 6f;
            for (int i = -1; i <= 1; i += 2)
            {
                GameObject go = Instantiate(flarePrefab, spawnPos, Quaternion.identity);
                CountermeasureFlare flare = go.GetComponent<CountermeasureFlare>();
                Vector3 ejectVel = (_rb != null ? _rb.linearVelocity * 0.4f : Vector3.zero)
                                   - transform.forward * 18f
                                   + transform.right * (i * 14f)
                                   - transform.up * 8f;
                flare.Eject(ejectVel);
            }

            if (flarePopClip != null && _health.team == Team.Player)
            {
                AudioSource.PlayClipAtPoint(flarePopClip, spawnPos, 0.7f);
            }
        }

        private void UpdatePlayerTargetLock()
        {
            AircraftHealth best = null;
            float bestScore = float.MaxValue;

            AircraftHealth[] all = FindObjectsByType<AircraftHealth>(FindObjectsSortMode.None);
            foreach (AircraftHealth candidate in all)
            {
                if (candidate == null || !candidate.IsAlive || candidate.team == _health.team) continue;
                Vector3 to = candidate.transform.position - transform.position;
                float dist = to.magnitude;
                if (dist > lockRange) continue;
                float angle = Vector3.Angle(transform.forward, to);
                if (angle > lockConeAngle) continue;

                float score = angle * 12f + dist * 0.25f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            if (best != LockedTarget)
            {
                LockedTarget = best;
                LockProgress = 0f;
            }

            if (LockedTarget != null)
            {
                LockProgress = Mathf.Min(1f, LockProgress + Time.deltaTime / lockDuration);

                // Compute ballistic lead point for HUD gun reticle
                Rigidbody targetRb = LockedTarget.GetComponent<Rigidbody>();
                Vector3 targetVel = targetRb != null ? targetRb.linearVelocity : Vector3.zero;
                float dist = Vector3.Distance(transform.position, LockedTarget.transform.position);
                float tof = dist / bulletSpeed;
                LeadPoint = LockedTarget.transform.position + targetVel * tof;

                _lockToneTimer -= Time.deltaTime;
                if (_lockToneTimer <= 0f)
                {
                    AudioClip clip = IsMissileLocked ? lockedToneClip : lockChirpClip;
                    if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.38f);
                    _lockToneTimer = IsMissileLocked ? 0.22f : 0.34f;
                }
            }
            else
            {
                LockProgress = 0f;
            }
        }

        private void CheckIncomingMissiles()
        {
            IncomingMissileAlert = false;
            foreach (HomingMissile m in HomingMissile.ActiveMissiles)
            {
                if (m != null && m.Target == _health)
                {
                    IncomingMissileAlert = true;
                    break;
                }
            }

            if (IncomingMissileAlert && missileWarningClip != null)
            {
                _rwrTimer -= Time.deltaTime;
                if (_rwrTimer <= 0f)
                {
                    AudioSource.PlayClipAtPoint(missileWarningClip, transform.position, 0.6f);
                    _rwrTimer = 0.45f;
                }
            }
        }
    }
}
