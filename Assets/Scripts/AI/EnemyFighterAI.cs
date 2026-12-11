using SkyStrike.Combat;
using SkyStrike.Flight;
using UnityEngine;

namespace SkyStrike.AI
{
    /// <summary>
    /// Tactical fighter AI state machine: Patrol, Lead-Pursuit Dogfight,
    /// High-G Evasive Break Turns + Flare Deployment, and Terrain Avoidance.
    /// </summary>
    [RequireComponent(typeof(FighterFlightController))]
    [RequireComponent(typeof(FighterWeapons))]
    [RequireComponent(typeof(AircraftHealth))]
    public class EnemyFighterAI : MonoBehaviour
    {
        public enum AIState { Patrol, Pursue, Evade, TerrainAvoid }

        public Transform playerTarget;
        public float skillLevel = 1.0f; // 1.0 = Bandit, 1.35 = Ace Pilot
        public AIState CurrentState { get; private set; } = AIState.Pursue;

        private FighterFlightController _flight;
        private FighterWeapons _weapons;
        private AircraftHealth _health;
        private Rigidbody _playerRb;

        private float _evadeTimer;
        private float _evadeDir = 1f;
        private float _missileCooldown = 7f;
        private float _lastHealth;

        private void Awake()
        {
            _flight = GetComponent<FighterFlightController>();
            _weapons = GetComponent<FighterWeapons>();
            _health = GetComponent<AircraftHealth>();
            _flight.isPlayerControlled = false;
            _lastHealth = _health.maxHealth;
        }

        public void Initialize(Transform player, float skill, string callsign)
        {
            playerTarget = player;
            skillLevel = skill;
            _health.displayName = callsign;
            _health.maxHealth = Mathf.Round(90f * skill);
            _health.ResetHealth();
            _lastHealth = _health.CurrentHealth;
            if (player != null) _playerRb = player.GetComponent<Rigidbody>();
            _flight.SetInitialAirborneState(120f);
        }

        private void Update()
        {
            if (!_health.IsAlive || playerTarget == null) return;

            // Detect damage or incoming missile -> trigger evasive break turn + flare
            bool underMissileThreat = IsUnderMissileThreat();
            if (_health.CurrentHealth < _lastHealth - 1f || underMissileThreat)
            {
                _lastHealth = _health.CurrentHealth;
                if (_evadeTimer <= 0f)
                {
                    _evadeTimer = Random.Range(2.4f, 4.0f);
                    _evadeDir = Random.value > 0.5f ? 1f : -1f;
                }
                if (underMissileThreat && Random.value < 0.08f)
                {
                    _weapons.DeployFlare();
                }
            }

            // State selection
            float groundAlt = SampleGroundHeight(transform.position);
            if (transform.position.y < groundAlt + 150f || transform.position.y < 140f)
            {
                CurrentState = AIState.TerrainAvoid;
            }
            else if (_evadeTimer > 0f)
            {
                _evadeTimer -= Time.deltaTime;
                CurrentState = AIState.Evade;
            }
            else
            {
                // Check if player is directly on our 6 o'clock close behind us
                Vector3 toPlayer = playerTarget.position - transform.position;
                float dist = toPlayer.magnitude;
                float angleBehind = Vector3.Angle(-transform.forward, toPlayer);
                if (dist < 420f && angleBehind < 32f)
                {
                    _evadeTimer = 2.6f;
                    _evadeDir = Random.value > 0.5f ? 1f : -1f;
                    CurrentState = AIState.Evade;
                }
                else
                {
                    CurrentState = dist < 3200f ? AIState.Pursue : AIState.Patrol;
                }
            }

            Vector3 steerTarget = ComputeSteerTarget();
            SteerToward(steerTarget);
            HandleCombatFiring();
        }

        private Vector3 ComputeSteerTarget()
        {
            switch (CurrentState)
            {
                case AIState.TerrainAvoid:
                    return transform.position + transform.forward * 300f + Vector3.up * 320f;

                case AIState.Evade:
                    return transform.position
                           + transform.right * (_evadeDir * 420f)
                           + transform.up * 220f
                           + transform.forward * 140f;

                case AIState.Pursue:
                    Vector3 pVel = _playerRb != null ? _playerRb.linearVelocity : Vector3.zero;
                    float dist = Vector3.Distance(transform.position, playerTarget.position);
                    float leadTime = Mathf.Clamp(dist / _weapons.bulletSpeed, 0.1f, 1.8f);
                    // Avoid flying directly into player when super close -> peel off
                    if (dist < 140f)
                    {
                        return playerTarget.position + Vector3.up * 240f + transform.right * 220f;
                    }
                    return playerTarget.position + pVel * leadTime;

                default:
                    float angle = Time.time * 0.25f;
                    return new Vector3(Mathf.Cos(angle) * 1200f, 550f, Mathf.Sin(angle) * 1200f);
            }
        }

        private void SteerToward(Vector3 worldTarget)
        {
            Vector3 localDir = transform.InverseTransformPoint(worldTarget).normalized;

            // Bank into the turn, then pull pitch
            float desiredRoll = Mathf.Clamp(-localDir.x * 2.2f, -1f, 1f);
            float desiredPitch = Mathf.Clamp(-localDir.y * 2.6f, -1f, 1f);
            float desiredYaw = Mathf.Clamp(localDir.x * 0.9f, -1f, 1f);

            // If target is behind us, roll hard and pull up to turn around quickly
            if (localDir.z < 0f)
            {
                desiredPitch = 1f;
                desiredRoll = localDir.x >= 0f ? -1f : 1f;
            }

            _flight.RollInput = Mathf.Lerp(_flight.RollInput, desiredRoll * skillLevel, Time.deltaTime * 6f);
            _flight.PitchInput = Mathf.Lerp(_flight.PitchInput, desiredPitch * skillLevel, Time.deltaTime * 6f);
            _flight.YawInput = Mathf.Lerp(_flight.YawInput, desiredYaw, Time.deltaTime * 5f);

            bool fast = CurrentState == AIState.Evade || Vector3.Distance(transform.position, playerTarget.position) > 900f;
            _flight.Throttle = fast ? 0.96f : 0.72f;
            _flight.AfterburnerInput = CurrentState == AIState.Evade;
        }

        private void HandleCombatFiring()
        {
            if (CurrentState != AIState.Pursue || playerTarget == null) return;
            AircraftHealth playerHealth = playerTarget.GetComponent<AircraftHealth>();
            if (playerHealth == null || !playerHealth.IsAlive) return;

            Vector3 toPlayer = playerTarget.position - transform.position;
            float dist = toPlayer.magnitude;
            float angle = Vector3.Angle(transform.forward, toPlayer);

            // Cannon bursts when lined up
            if (dist < 780f && angle < 11f * skillLevel)
            {
                _weapons.FireCannon();
            }

            // Occasional heat-seeking missile launch
            _missileCooldown -= Time.deltaTime;
            if (_missileCooldown <= 0f && dist > 320f && dist < 1200f && angle < 16f)
            {
                if (_weapons.FireMissile(playerHealth))
                {
                    _missileCooldown = Random.Range(9f, 15f) / skillLevel;
                }
            }
        }

        private bool IsUnderMissileThreat()
        {
            foreach (HomingMissile m in HomingMissile.ActiveMissiles)
            {
                if (m != null && m.Target == _health) return true;
            }
            return false;
        }

        private static float SampleGroundHeight(Vector3 pos)
        {
            if (Terrain.activeTerrain != null)
            {
                return Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
            }
            return 0f;
        }
    }
}
