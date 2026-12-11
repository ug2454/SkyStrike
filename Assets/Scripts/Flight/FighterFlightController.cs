using UnityEngine;

namespace SkyStrike.Flight
{
    /// <summary>
    /// Realistic 6-DOF combat aircraft aerodynamics for Unity 6.
    /// Models Lift (airspeed, altitude air density, AoA curve + stall), Drag,
    /// Thrust + Afterburner, Flaps, Airbrakes, Landing Gear, and High-G Contrails.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FighterFlightController : MonoBehaviour
    {
        [Header("Control Mode")]
        public bool isPlayerControlled = true;

        [Header("Aerodynamics")]
        public float maxThrust = 72000f;
        public float afterburnerMultiplier = 1.65f;
        public float liftCoefficient = 16.5f;
        public float dragCoefficient = 0.011f;
        public float airbrakeDragMultiplier = 2.6f;
        public float stallSpeed = 42f;
        public float maxSpeed = 240f;

        [Header("Control Authority")]
        public float pitchTorque = 34000f;
        public float rollTorque = 42000f;
        public float yawTorque = 16000f;
        public float angularStability = 3.2f;

        [Header("Visuals & Audio")]
        public Transform[] afterburnerFlames;
        public TrailRenderer[] wingtipContrails;
        public AudioSource engineAudio;
        public AudioClip stallAlarmClip;

        // Live telemetry for HUD & AI
        public float Throttle { get; set; } = 0.72f;
        public bool AfterburnerActive { get; private set; }
        public bool AirbrakeActive { get; private set; }
        public int FlapsIndex { get; private set; } // 0 = 0°, 1 = 15°, 2 = 30°
        public bool GearDown { get; private set; }
        public bool IsStalling { get; private set; }
        public bool IsGrounded { get; private set; }
        public float Airspeed { get; private set; }
        public float SpeedKnots => Airspeed * 1.94384f;
        public float AltitudeFeet => Mathf.Max(0f, transform.position.y * 3.28084f);
        public float HeadingDegrees => (transform.eulerAngles.y % 360f + 360f) % 360f;
        public float VerticalSpeedFpm => _rb != null ? _rb.linearVelocity.y * 196.85f : 0f;
        public float GForce { get; private set; } = 1f;

        // Inputs (-1..1), set by Player or AI
        public float PitchInput { get; set; }
        public float RollInput { get; set; }
        public float YawInput { get; set; }
        public bool AfterburnerInput { get; set; }

        private Rigidbody _rb;
        private Vector3 _prevVelocity;
        private float _stallAlarmTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1200f;
            _rb.linearDamping = 0.08f;
            _rb.angularDamping = 2.4f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void SetInitialAirborneState(float forwardSpeed = 125f)
        {
            Throttle = 0.75f;
            GearDown = false;
            if (_rb != null)
            {
                _rb.linearVelocity = transform.forward * forwardSpeed;
            }
        }

        public void SetRunwayReadyState()
        {
            Throttle = 0f;
            GearDown = true;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        private void Update()
        {
            if (isPlayerControlled)
            {
                ReadPlayerInput();
            }

            UpdateVisualEffects();
            UpdateEngineAudio();
        }

        private void ReadPlayerInput()
        {
            // Pitch: W/Up nose down (stick forward), S/Down nose up (pull back)
            float pitch = 0f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) pitch += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) pitch -= 1f;
            PitchInput = Mathf.Lerp(PitchInput, pitch, Time.deltaTime * 10f);

            // Roll: A/Left roll left, D/Right roll right
            float roll = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) roll += 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) roll -= 1f;
            RollInput = Mathf.Lerp(RollInput, roll, Time.deltaTime * 12f);

            // Yaw: Q/E rudder
            float yaw = 0f;
            if (Input.GetKey(KeyCode.E)) yaw += 1f;
            if (Input.GetKey(KeyCode.Q)) yaw -= 1f;
            YawInput = Mathf.Lerp(YawInput, yaw, Time.deltaTime * 8f);

            // Throttle: R / = increase, T / - decrease, LeftShift = Afterburner
            if (Input.GetKey(KeyCode.R) || Input.GetKey(KeyCode.Equals))
                Throttle = Mathf.Clamp01(Throttle + Time.deltaTime * 0.65f);
            if (Input.GetKey(KeyCode.T) || Input.GetKey(KeyCode.Minus))
                Throttle = Mathf.Clamp01(Throttle - Time.deltaTime * 0.65f);

            AfterburnerInput = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (AfterburnerInput) Throttle = 1f;

            AirbrakeActive = Input.GetKey(KeyCode.X);

            if (Input.GetKeyDown(KeyCode.G)) GearDown = !GearDown;
            if (Input.GetKeyDown(KeyCode.K)) FlapsIndex = (FlapsIndex + 1) % 3;
        }

        private void FixedUpdate()
        {
            Vector3 vel = _rb.linearVelocity;
            Airspeed = vel.magnitude;

            // Ground check for runway takeoff/landing
            IsGrounded = Physics.Raycast(transform.position, Vector3.down, 4.2f);

            // Air density decreases smoothly with altitude
            float airDensity = Mathf.Clamp(1f - transform.position.y / 14000f, 0.25f, 1.0f);
            AfterburnerActive = AfterburnerInput && Throttle > 0.85f;

            // 1. Thrust
            float thrustForce = Throttle * maxThrust * (AfterburnerActive ? afterburnerMultiplier : 1f);
            _rb.AddForce(transform.forward * thrustForce, ForceMode.Force);

            // 2. Angle of Attack & Lift
            Vector3 localVel = transform.InverseTransformDirection(vel);
            float forwardSpeed = Mathf.Max(0f, localVel.z);
            float aoaDeg = forwardSpeed > 5f ? Mathf.Atan2(-localVel.y, forwardSpeed) * Mathf.Rad2Deg : 0f;

            float flapBonus = 1f + FlapsIndex * 0.22f;
            // Realistic stall drop-off above 22 deg AoA or below stall speed when airborne
            IsStalling = !IsGrounded && (forwardSpeed < stallSpeed || Mathf.Abs(aoaDeg) > 25f);
            float aoaFactor = Mathf.Clamp((aoaDeg + 4.5f) / 15f, -0.6f, 1.35f);
            if (Mathf.Abs(aoaDeg) > 22f) aoaFactor *= 0.45f;

            float liftMag = forwardSpeed * forwardSpeed * liftCoefficient * airDensity * flapBonus * Mathf.Clamp(aoaFactor, -0.4f, 1.25f) * 0.08f;
            // Blend automatic counter-gravity assist at cruise speeds so flying feels crisp & stable
            float cruiseSupport = Mathf.InverseLerp(stallSpeed * 0.85f, stallSpeed * 1.6f, forwardSpeed);
            Vector3 liftForce = transform.up * Mathf.Max(liftMag, cruiseSupport * _rb.mass * 9.81f * Mathf.Max(0f, Vector3.Dot(transform.up, Vector3.up)));
            _rb.AddForce(liftForce, ForceMode.Force);

            // 3. Induced & Parasitic Drag + Sideslip Damping (keeps nose aligned with flight path)
            float dragMult = 1f + (AirbrakeActive ? airbrakeDragMultiplier : 0f) + FlapsIndex * 0.25f + (GearDown ? 0.2f : 0f);
            Vector3 dragForce = -vel.normalized * (Airspeed * Airspeed * dragCoefficient * airDensity * dragMult);
            _rb.AddForce(dragForce, ForceMode.Force);

            // Strong lateral/vertical weathervane alignment (aerodynamic keel stability)
            Vector3 correctedLocalVel = localVel;
            correctedLocalVel.x = Mathf.Lerp(localVel.x, 0f, Time.fixedDeltaTime * 3.8f);
            correctedLocalVel.y = Mathf.Lerp(localVel.y, 0f, Time.fixedDeltaTime * 2.2f);
            _rb.linearVelocity = Vector3.ClampMagnitude(transform.TransformDirection(correctedLocalVel), maxSpeed);

            // Ground wheel brakes
            if (IsGrounded && (AirbrakeActive || Input.GetKey(KeyCode.B)) && isPlayerControlled)
            {
                _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, Vector3.zero, Time.fixedDeltaTime * 2.5f);
            }

            // 4. Control Surface Torques (scale with airspeed so controls feel alive in flight)
            float authority = Mathf.Clamp(forwardSpeed / 85f, 0.28f, 1.35f);
            Vector3 torque = new Vector3(
                -PitchInput * pitchTorque * authority,
                YawInput * yawTorque * authority,
                RollInput * rollTorque * authority);
            _rb.AddRelativeTorque(torque, ForceMode.Force);

            // Stall nose-drop tendency
            if (IsStalling)
            {
                _rb.AddTorque(transform.right * (pitchTorque * 0.22f), ForceMode.Force);
            }

            // Compute instantaneous G-Force
            Vector3 accel = (_rb.linearVelocity - _prevVelocity) / Time.fixedDeltaTime;
            GForce = Mathf.Clamp(1f + Vector3.Dot(accel, transform.up) / 9.81f, -3f, 9.5f);
            _prevVelocity = _rb.linearVelocity;

            // Prevent sinking below ocean surface
            if (transform.position.y < 3.5f)
            {
                Vector3 p = transform.position;
                p.y = 3.5f;
                transform.position = p;
                if (_rb.linearVelocity.y < 0f)
                {
                    _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 12f, _rb.linearVelocity.z);
                }
            }
        }

        private void UpdateVisualEffects()
        {
            if (afterburnerFlames != null)
            {
                float flameLen = AfterburnerActive
                    ? 1.55f + Mathf.Sin(Time.time * 48f) * 0.25f
                    : Mathf.Lerp(0.18f, 0.75f, Throttle);
                foreach (Transform f in afterburnerFlames)
                {
                    if (f == null) continue;
                    f.gameObject.SetActive(Throttle > 0.05f);
                    f.localScale = new Vector3(AfterburnerActive ? 0.52f : 0.34f, AfterburnerActive ? 0.52f : 0.34f, flameLen);
                }
            }

            if (wingtipContrails != null)
            {
                bool emit = !IsGrounded && (GForce > 2.4f || AfterburnerActive || Airspeed > 155f);
                foreach (TrailRenderer tr in wingtipContrails)
                {
                    if (tr != null) tr.emitting = emit;
                }
            }
        }

        private void UpdateEngineAudio()
        {
            if (engineAudio != null)
            {
                engineAudio.pitch = Mathf.Lerp(0.65f, AfterburnerActive ? 1.55f : 1.22f, Throttle);
                engineAudio.volume = isPlayerControlled
                    ? Mathf.Lerp(0.18f, AfterburnerActive ? 0.65f : 0.45f, Throttle)
                    : 0.25f;
            }

            if (isPlayerControlled && IsStalling && stallAlarmClip != null)
            {
                _stallAlarmTimer -= Time.deltaTime;
                if (_stallAlarmTimer <= 0f)
                {
                    AudioSource.PlayClipAtPoint(stallAlarmClip, transform.position, 0.55f);
                    _stallAlarmTimer = 0.65f;
                }
            }
        }
    }
}
