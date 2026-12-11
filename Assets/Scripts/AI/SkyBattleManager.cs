using System.Collections.Generic;
using SkyStrike.Combat;
using SkyStrike.Flight;
using UnityEngine;

namespace SkyStrike.AI
{
    /// <summary>
    /// Orchestrates escalating dogfight waves, enemy squadron spawning, scoring,
    /// and switching between Instant Air Scramble and Airbase Runway Takeoff.
    /// </summary>
    public class SkyBattleManager : MonoBehaviour
    {
        public FighterFlightController playerFlight;
        public AircraftHealth playerHealth;
        public FighterWeapons playerWeapons;
        public GameObject enemyJetPrefab;
        public Transform runwaySpawnPoint;
        public Transform airScrambleSpawnPoint;

        public int CurrentWave { get; private set; }
        public int Score { get; private set; }
        public int Kills { get; private set; }
        public bool IsPlayerDead => playerHealth != null && !playerHealth.IsAlive;
        public string StatusBanner { get; private set; } = "SCRAMBLE — ENGAGE HOSTILES";

        public readonly List<AircraftHealth> ActiveEnemies = new List<AircraftHealth>();

        private float _nextWaveTimer = -1f;
        private float _bannerTimer = 4f;

        private void OnEnable()
        {
            AircraftHealth.OnAircraftDestroyed += HandleAircraftDestroyed;
        }

        private void OnDisable()
        {
            AircraftHealth.OnAircraftDestroyed -= HandleAircraftDestroyed;
        }

        private void Start()
        {
            StartAirScramble();
        }

        private void Update()
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.deltaTime;
                if (_bannerTimer <= 0f) StatusBanner = "";
            }

            if (_nextWaveTimer > 0f)
            {
                _nextWaveTimer -= Time.deltaTime;
                if (_nextWaveTimer <= 0f)
                {
                    SpawnNextWave();
                }
            }

            if (Input.GetKeyDown(KeyCode.N))
            {
                TeleportToRunway();
            }
            if (IsPlayerDead && Input.GetKeyDown(KeyCode.Return))
            {
                StartAirScramble();
            }
        }

        public void StartAirScramble()
        {
            ClearEnemies();
            CurrentWave = 0;
            Score = 0;
            Kills = 0;

            if (playerHealth != null)
            {
                playerHealth.gameObject.SetActive(true);
                playerHealth.ResetHealth();
            }
            if (playerWeapons != null) playerWeapons.Rearm();

            if (playerFlight != null && airScrambleSpawnPoint != null)
            {
                playerFlight.transform.SetPositionAndRotation(airScrambleSpawnPoint.position, airScrambleSpawnPoint.rotation);
                playerFlight.SetInitialAirborneState(135f);
            }

            SpawnNextWave();
        }

        public void TeleportToRunway()
        {
            if (playerHealth != null)
            {
                playerHealth.gameObject.SetActive(true);
                playerHealth.ResetHealth();
            }
            if (playerWeapons != null) playerWeapons.Rearm();

            if (playerFlight != null && runwaySpawnPoint != null)
            {
                playerFlight.transform.SetPositionAndRotation(runwaySpawnPoint.position, runwaySpawnPoint.rotation);
                playerFlight.SetRunwayReadyState();
                ShowBanner("AIRBASE RUNWAY 09 — HOLD SHIFT / R TO TAKE OFF!", 5f);
            }
        }

        private void SpawnNextWave()
        {
            CurrentWave++;
            int count = Mathf.Min(2 + CurrentWave, 7);
            bool hasAce = CurrentWave >= 2;

            if (playerWeapons != null) playerWeapons.Rearm();
            if (playerHealth != null && playerHealth.IsAlive && CurrentWave > 1)
            {
                playerHealth.ResetHealth();
            }

            Vector3 center = playerFlight != null ? playerFlight.transform.position : Vector3.up * 500f;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                float dist = Random.Range(950f, 1550f);
                Vector3 spawnPos = center + new Vector3(Mathf.Cos(ang) * dist, Random.Range(80f, 320f), Mathf.Sin(ang) * dist);
                spawnPos.y = Mathf.Max(spawnPos.y, 420f);

                Quaternion rot = Quaternion.LookRotation((center - spawnPos).normalized);
                GameObject go = Instantiate(enemyJetPrefab, spawnPos, rot);
                bool isAce = hasAce && i == 0;
                string callsign = isAce ? $"ACE-{CurrentWave}" : $"BANDIT-{i + 1}";
                go.name = callsign;

                EnemyFighterAI ai = go.GetComponent<EnemyFighterAI>();
                ai.Initialize(playerFlight != null ? playerFlight.transform : null, isAce ? 1.3f : 1.0f, callsign);
                ActiveEnemies.Add(go.GetComponent<AircraftHealth>());
            }

            ShowBanner($"WAVE {CurrentWave} — {count} HOSTILES INBOUND" + (hasAce ? " (ACE DETECTED)" : ""), 4.5f);
        }

        private void HandleAircraftDestroyed(AircraftHealth victim, AircraftHealth attacker)
        {
            if (victim.team == Team.Enemy)
            {
                ActiveEnemies.Remove(victim);
                Kills++;
                Score += victim.displayName.StartsWith("ACE") ? 500 : 200;

                if (ActiveEnemies.Count == 0 && !IsPlayerDead)
                {
                    ShowBanner($"WAVE {CurrentWave} CLEARED! REARMING FOR NEXT WAVE...", 3.5f);
                    _nextWaveTimer = 3.5f;
                }
            }
            else if (victim.team == Team.Player)
            {
                ShowBanner("AIRCRAFT DESTROYED — PRESS ENTER TO SCRAMBLE AGAIN", 99f);
            }
        }

        private void ClearEnemies()
        {
            foreach (AircraftHealth e in ActiveEnemies)
            {
                if (e != null) Destroy(e.gameObject);
            }
            ActiveEnemies.Clear();
        }

        private void ShowBanner(string msg, float duration)
        {
            StatusBanner = msg;
            _bannerTimer = duration;
        }
    }
}
