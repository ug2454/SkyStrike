using UnityEngine;

namespace SkyStrike.World
{
    /// <summary>
    /// Generates drifting volumetric-style cloud layers and dynamic time-of-day sky lighting (L key).
    /// </summary>
    public class SkyWorldBuilder : MonoBehaviour
    {
        public Light sunLight;
        public int cloudCount = 65;

        private int _timeOfDayIndex; // 0 = Golden Sunset, 1 = High Noon, 2 = Dusk
        private Transform _cloudRoot;

        private void Start()
        {
            SpawnClouds();
            ApplyTimeOfDay(0);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.L))
            {
                _timeOfDayIndex = (_timeOfDayIndex + 1) % 3;
                ApplyTimeOfDay(_timeOfDayIndex);
            }

            if (_cloudRoot != null)
            {
                _cloudRoot.position += Vector3.right * (6f * Time.deltaTime);
                if (_cloudRoot.position.x > 1200f) _cloudRoot.position = new Vector3(-1200f, 0f, 0f);
            }
        }

        private void SpawnClouds()
        {
            _cloudRoot = new GameObject("CloudLayer").transform;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material cloudMat = new Material(sh) { color = new Color(0.95f, 0.96f, 0.98f, 0.9f) };

            Random.InitState(2026);
            for (int i = 0; i < cloudCount; i++)
            {
                GameObject cluster = new GameObject($"Cloud_{i}");
                cluster.transform.SetParent(_cloudRoot, false);
                cluster.transform.position = new Vector3(
                    Random.Range(-3200f, 3200f),
                    Random.Range(420f, 1150f),
                    Random.Range(-3200f, 3200f));

                int puffs = Random.Range(3, 6);
                for (int p = 0; p < puffs; p++)
                {
                    GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    puff.transform.SetParent(cluster.transform, false);
                    puff.transform.localPosition = new Vector3(Random.Range(-55f, 55f), Random.Range(-10f, 16f), Random.Range(-45f, 45f));
                    puff.transform.localScale = new Vector3(Random.Range(75f, 150f), Random.Range(28f, 52f), Random.Range(70f, 140f));
                    Destroy(puff.GetComponent<Collider>());
                    Renderer r = puff.GetComponent<Renderer>();
                    r.sharedMaterial = cloudMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        public void ApplyTimeOfDay(int mode)
        {
            Camera cam = Camera.main;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            if (mode == 0)
            {
                // Golden Sunset (dramatic Ace Combat sky)
                if (sunLight != null)
                {
                    sunLight.transform.rotation = Quaternion.Euler(16f, -40f, 0f);
                    sunLight.color = new Color(1f, 0.78f, 0.52f);
                    sunLight.intensity = 1.45f;
                }
                Color sky = new Color(0.28f, 0.44f, 0.68f);
                if (cam != null) cam.backgroundColor = sky;
                RenderSettings.fogColor = new Color(0.68f, 0.58f, 0.54f);
                RenderSettings.fogDensity = 0.00018f;
            }
            else if (mode == 1)
            {
                // High Noon
                if (sunLight != null)
                {
                    sunLight.transform.rotation = Quaternion.Euler(58f, -25f, 0f);
                    sunLight.color = new Color(1f, 0.98f, 0.92f);
                    sunLight.intensity = 1.55f;
                }
                Color sky = new Color(0.32f, 0.62f, 0.92f);
                if (cam != null) cam.backgroundColor = sky;
                RenderSettings.fogColor = new Color(0.62f, 0.78f, 0.94f);
                RenderSettings.fogDensity = 0.00014f;
            }
            else
            {
                // Twilight Dusk
                if (sunLight != null)
                {
                    sunLight.transform.rotation = Quaternion.Euler(8f, 130f, 0f);
                    sunLight.color = new Color(0.55f, 0.62f, 0.95f);
                    sunLight.intensity = 0.75f;
                }
                Color sky = new Color(0.08f, 0.12f, 0.24f);
                if (cam != null) cam.backgroundColor = sky;
                RenderSettings.fogColor = new Color(0.14f, 0.18f, 0.30f);
                RenderSettings.fogDensity = 0.00024f;
            }
        }
    }
}
