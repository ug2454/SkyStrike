using UnityEngine;

namespace SkyStrike.Combat
{
    /// <summary>
    /// High-velocity glowing 30mm autocannon tracer round with swept raycast hit detection.
    /// </summary>
    public class TracerBullet : MonoBehaviour
    {
        public float damage = 14f;
        public float lifetime = 3.2f;

        private Vector3 _velocity;
        private AircraftHealth _owner;
        private float _age;

        public void Launch(Vector3 velocity, AircraftHealth owner, float dmg)
        {
            _velocity = velocity;
            _owner = owner;
            damage = dmg;
            transform.rotation = Quaternion.LookRotation(velocity.normalized);
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 step = _velocity * Time.deltaTime;
            if (Physics.Raycast(transform.position, step.normalized, out RaycastHit hit, step.magnitude + 1.5f))
            {
                AircraftHealth target = hit.collider.GetComponentInParent<AircraftHealth>();
                if (target != null && target != _owner)
                {
                    if (_owner == null || target.team != _owner.team)
                    {
                        target.TakeDamage(damage, _owner);
                        SpawnHitSpark(hit.point);
                        Destroy(gameObject);
                        return;
                    }
                }
                else if (target == null)
                {
                    SpawnHitSpark(hit.point);
                    Destroy(gameObject);
                    return;
                }
            }

            transform.position += step;
        }

        private static void SpawnHitSpark(Vector3 pos)
        {
            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "HitSpark";
            spark.transform.position = pos;
            spark.transform.localScale = Vector3.one * 1.4f;
            Destroy(spark.GetComponent<Collider>());
            Renderer r = spark.GetComponent<Renderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            r.material = new Material(sh) { color = new Color(1f, 0.85f, 0.35f) };
            Destroy(spark, 0.08f);
        }
    }
}
