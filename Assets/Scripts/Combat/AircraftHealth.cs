using System;
using UnityEngine;

namespace SkyStrike.Combat
{
    public enum Team { Player, Enemy }

    /// <summary>
    /// Tracks aircraft durability, damaged smoke trail, fiery explosion VFX, and death events.
    /// </summary>
    public class AircraftHealth : MonoBehaviour
    {
        public Team team = Team.Enemy;
        public string displayName = "BANDIT";
        public float maxHealth = 100f;
        public float CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0f;

        public AudioClip explosionClip;
        public AudioClip hitClip;
        public ParticleSystem damageSmoke;

        public static event Action<AircraftHealth, AircraftHealth> OnAircraftDestroyed;

        private void Awake()
        {
            CurrentHealth = maxHealth;
            if (damageSmoke != null) damageSmoke.Stop();
        }

        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            if (damageSmoke != null) damageSmoke.Stop();
        }

        public void TakeDamage(float amount, AircraftHealth attacker)
        {
            if (!IsAlive) return;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

            if (attacker != null && attacker.team == Team.Player && hitClip != null)
            {
                AudioSource.PlayClipAtPoint(hitClip, attacker.transform.position, 0.65f);
            }

            if (CurrentHealth < maxHealth * 0.55f && damageSmoke != null && !damageSmoke.isPlaying)
            {
                damageSmoke.Play();
            }

            if (CurrentHealth <= 0f)
            {
                Explode(attacker);
            }
        }

        private void Explode(AircraftHealth attacker)
        {
            SpawnExplosionVFX(transform.position);
            if (explosionClip != null)
            {
                AudioSource.PlayClipAtPoint(explosionClip, transform.position, 1.0f);
            }

            OnAircraftDestroyed?.Invoke(this, attacker);

            if (team == Team.Enemy)
            {
                Destroy(gameObject, 0.05f);
            }
            else
            {
                // Player stays in scene for respawn/mission-over UI
                gameObject.SetActive(false);
            }
        }

        public static void SpawnExplosionVFX(Vector3 pos)
        {
            GameObject fx = new GameObject("ExplosionVFX");
            fx.transform.position = pos;

            ParticleSystem ps = fx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 45f);
            main.startSize = new ParticleSystem.MinMaxCurve(3.5f, 10f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.9f, 0.35f));
            main.loop = false;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.5f;

            var renderer = fx.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            renderer.material = new Material(sh) { color = new Color(1f, 0.65f, 0.15f) };

            Light flash = fx.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.6f, 0.2f);
            flash.range = 80f;
            flash.intensity = 10f;

            ps.Play();
            Destroy(fx, 1.8f);
        }
    }
}
