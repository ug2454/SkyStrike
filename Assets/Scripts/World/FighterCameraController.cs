using SkyStrike.Combat;
using SkyStrike.Flight;
using UnityEngine;

namespace SkyStrike.World
{
    /// <summary>
    /// Fighter camera supporting 3 views (C key):
    /// 0 = Dynamic Chase Cam (speed FOV + afterburner shake)
    /// 1 = 3D Fighter Cockpit View (shows CockpitFrame)
    /// 2 = Target-Focus Dogfight Cam
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FighterCameraController : MonoBehaviour
    {
        public FighterFlightController targetFlight;
        public FighterWeapons targetWeapons;
        public GameObject cockpitFrameObject;

        public int CameraMode { get; private set; } // 0=Chase, 1=Cockpit, 2=TargetFocus
        public string CameraModeName => CameraMode switch
        {
            1 => "COCKPIT",
            2 => "TARGET CAM",
            _ => "CHASE CAM"
        };

        private Camera _cam;
        private Vector3 _smoothVel;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.farClipPlane = 12000f;
            _cam.nearClipPlane = 0.25f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.C))
            {
                CameraMode = (CameraMode + 1) % 3;
                if (cockpitFrameObject != null)
                {
                    cockpitFrameObject.SetActive(CameraMode == 1);
                }
            }
        }

        private void LateUpdate()
        {
            if (targetFlight == null || !targetFlight.gameObject.activeInHierarchy) return;

            Transform jet = targetFlight.transform;
            float targetFov = targetFlight.AfterburnerActive ? 78f : Mathf.Lerp(60f, 70f, targetFlight.Airspeed / 200f);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 5f);

            Vector3 shake = Vector3.zero;
            if (targetFlight.AfterburnerActive)
            {
                shake = Random.insideUnitSphere * 0.12f;
            }
            else if (Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0))
            {
                shake = Random.insideUnitSphere * 0.08f;
            }

            if (CameraMode == 1)
            {
                // 3D Cockpit View (inside canopy looking forward)
                transform.position = jet.TransformPoint(new Vector3(0f, 1.05f, 2.35f)) + shake * 0.25f;
                transform.rotation = jet.rotation;
            }
            else if (CameraMode == 2 && targetWeapons != null && targetWeapons.LockedTarget != null)
            {
                // Target-Focus Dogfight Cam
                Vector3 desiredPos = jet.TransformPoint(new Vector3(0f, 5.2f, -19.5f));
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 10f) + shake;
                Vector3 lookTarget = Vector3.Lerp(jet.position + jet.forward * 50f, targetWeapons.LockedTarget.transform.position, 0.55f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookTarget - transform.position, jet.up), Time.deltaTime * 8f);
            }
            else
            {
                // Dynamic Chase Cam
                Vector3 offset = new Vector3(0f, 4.6f, targetFlight.AfterburnerActive ? -21.5f : -18.5f);
                Vector3 desiredPos = jet.TransformPoint(offset);
                transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _smoothVel, 0.08f) + shake;
                Quaternion desiredRot = Quaternion.LookRotation(jet.position + jet.forward * 60f - transform.position, Vector3.Lerp(Vector3.up, jet.up, 0.65f));
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 9f);
            }
        }
    }
}
