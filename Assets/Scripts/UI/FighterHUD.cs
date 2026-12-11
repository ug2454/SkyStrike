using SkyStrike.AI;
using SkyStrike.Combat;
using SkyStrike.Flight;
using SkyStrike.World;
using UnityEngine;

namespace SkyStrike.UI
{
    /// <summary>
    /// Crisp military fighter avionics HUD: airspeed, altitude, heading tape,
    /// throttle/afterburner bar, 3D target lock diamonds, ballistic lead reticle,
    /// tactical radar minimap, and stall/missile warnings.
    /// </summary>
    public class FighterHUD : MonoBehaviour
    {
        public FighterFlightController playerFlight;
        public FighterWeapons playerWeapons;
        public AircraftHealth playerHealth;
        public SkyBattleManager battleManager;
        public FighterCameraController cameraController;

        private Texture2D _whiteTex;
        private GUIStyle _hudLabel;
        private GUIStyle _hudBold;
        private GUIStyle _centerStyle;
        private GUIStyle _warnStyle;
        private GUIStyle _smallStyle;

        private void Awake()
        {
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void EnsureStyles()
        {
            if (_hudLabel != null) return;
            Color hudGreen = new Color(0.22f, 1f, 0.58f, 0.95f);

            _hudLabel = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = hudGreen }
            };
            _hudBold = new GUIStyle(_hudLabel)
            {
                fontSize = 20
            };
            _centerStyle = new GUIStyle(_hudBold)
            {
                alignment = TextAnchor.MiddleCenter
            };
            _warnStyle = new GUIStyle(_centerStyle)
            {
                fontSize = 22,
                normal = { textColor = new Color(1f, 0.24f, 0.22f) }
            };
            _smallStyle = new GUIStyle(_hudLabel)
            {
                fontSize = 12,
                fontStyle = FontStyle.Normal
            };
        }

        private void OnGUI()
        {
            if (playerFlight == null) return;
            EnsureStyles();

            float w = Screen.width;
            float h = Screen.height;
            Color green = new Color(0.22f, 1f, 0.58f, 0.92f);
            Color panelBg = new Color(0.03f, 0.08f, 0.06f, 0.62f);

            // 1. Center Boresight Crosshair
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            DrawRect(new Rect(cx - 18, cy - 1, 12, 2), green);
            DrawRect(new Rect(cx + 6, cy - 1, 12, 2), green);
            DrawRect(new Rect(cx - 1, cy - 18, 2, 12), green);
            DrawRect(new Rect(cx - 1, cy + 6, 2, 12), green);

            // 2. Top-Center Heading & Wave/Score
            DrawRect(new Rect(cx - 130, 14, 260, 34), panelBg);
            GUI.Label(new Rect(cx - 130, 16, 260, 30), $"HDG {playerFlight.HeadingDegrees:000}°  |  {Cardinal(playerFlight.HeadingDegrees)}", _centerStyle);

            if (battleManager != null)
            {
                DrawRect(new Rect(w - 270, 14, 250, 68), panelBg);
                GUI.Label(new Rect(w - 256, 20, 230, 28), $"WAVE {battleManager.CurrentWave}   BANDITS: {battleManager.ActiveEnemies.Count}", _hudLabel);
                GUI.Label(new Rect(w - 256, 46, 230, 28), $"SCORE: {battleManager.Score}   KILLS: {battleManager.Kills}", _hudLabel);
            }

            // 3. Left Telemetry Panel (Airspeed, Throttle, Flaps, Gear, G-Force)
            DrawRect(new Rect(20, cy - 95, 210, 195), panelBg);
            GUI.Label(new Rect(34, cy - 86, 190, 28), $"SPD  {playerFlight.SpeedKnots:0} KTS", _hudBold);
            string thrText = playerFlight.AfterburnerActive ? "AFTERBURNER!" : $"THR  {playerFlight.Throttle * 100f:0}%";
            GUI.Label(new Rect(34, cy - 54, 190, 24), thrText, _hudLabel);
            DrawBar(new Rect(34, cy - 28, 178, 12), playerFlight.Throttle, playerFlight.AfterburnerActive ? new Color(1f, 0.55f, 0.15f) : green);
            GUI.Label(new Rect(34, cy - 8, 190, 22), $"G-LOAD: {playerFlight.GForce:0.0}G", _hudLabel);
            GUI.Label(new Rect(34, cy + 16, 190, 22), $"FLAPS: {playerFlight.FlapsIndex * 15}°   GEAR: {(playerFlight.GearDown ? "DN" : "UP")}", _smallStyle);
            if (cameraController != null)
            {
                GUI.Label(new Rect(34, cy + 40, 190, 22), $"CAM (C): {cameraController.CameraModeName}", _smallStyle);
            }
            if (playerFlight.AirbrakeActive)
            {
                GUI.Label(new Rect(34, cy + 64, 190, 22), "AIRBRAKE ACTIVE", _warnStyle);
            }

            // 4. Right Telemetry Panel (Altitude, VSI, Hull Integrity)
            DrawRect(new Rect(w - 230, cy - 85, 210, 165), panelBg);
            GUI.Label(new Rect(w - 216, cy - 76, 190, 28), $"ALT  {playerFlight.AltitudeFeet:0} FT", _hudBold);
            GUI.Label(new Rect(w - 216, cy - 44, 190, 24), $"VSI  {playerFlight.VerticalSpeedFpm:+0;-0;0} FPM", _hudLabel);
            if (playerHealth != null)
            {
                float hpPct = playerHealth.CurrentHealth / Mathf.Max(1f, playerHealth.maxHealth);
                GUI.Label(new Rect(w - 216, cy - 12, 190, 24), $"HULL  {hpPct * 100f:0}%", _hudLabel);
                DrawBar(new Rect(w - 216, cy + 16, 178, 14), hpPct, hpPct > 0.35f ? green : new Color(1f, 0.25f, 0.2f));
            }

            // 5. Weapons Panel (Bottom-Left)
            if (playerWeapons != null)
            {
                DrawRect(new Rect(20, h - 125, 250, 74), panelBg);
                GUI.Label(new Rect(34, h - 116, 230, 26), $"CANNON: 30MM  [INF]", _hudLabel);
                GUI.Label(new Rect(34, h - 90, 230, 26), $"MISSILES (M/RMB): {playerWeapons.MissilesRemaining}   FLARES (F): {playerWeapons.FlaresRemaining}", _smallStyle);
            }

            // 6. Tactical Radar Minimap (Bottom-Right)
            DrawRadar(new Rect(w - 170, h - 200, 150, 150));

            // 7. 3D-Projected Target Diamonds & Ballistic Lead Reticle
            DrawTargetMarkers();

            // 8. Cockpit Warnings & Status Banners
            float warnY = 66f;
            if (playerWeapons != null && playerWeapons.IncomingMissileAlert && Mathf.Sin(Time.time * 18f) > 0f)
            {
                GUI.Label(new Rect(cx - 260, warnY, 520, 32), "!! MISSILE INCOMING — PRESS F FOR FLARES !!", _warnStyle);
                warnY += 34f;
            }
            if (playerFlight.IsStalling && Mathf.Sin(Time.time * 12f) > 0f)
            {
                GUI.Label(new Rect(cx - 220, warnY, 440, 32), "!! STALL — PUSH NOSE DOWN / ADD THROTTLE !!", _warnStyle);
                warnY += 34f;
            }
            if (battleManager != null && !string.IsNullOrEmpty(battleManager.StatusBanner))
            {
                DrawRect(new Rect(cx - 300, warnY + 6, 600, 36), panelBg);
                GUI.Label(new Rect(cx - 300, warnY + 8, 600, 32), battleManager.StatusBanner, _centerStyle);
            }

            // 9. Controls Bar (Bottom)
            DrawRect(new Rect(20, h - 38, w - 40, 26), panelBg);
            GUI.Label(
                new Rect(30, h - 35, w - 60, 22),
                "W/S: Pitch  |  A/D: Roll  |  Q/E: Yaw  |  R/T: Throttle  |  SHIFT: Afterburner  |  SPACE/LMB: Cannon  |  M/RMB: Missile  |  F: Flares  |  C: Camera  |  L: Sky Time  |  N: Runway",
                _smallStyle);
        }

        private void DrawTargetMarkers()
        {
            Camera cam = Camera.main;
            if (cam == null || battleManager == null) return;

            foreach (AircraftHealth enemy in battleManager.ActiveEnemies)
            {
                if (enemy == null || !enemy.IsAlive) continue;
                Vector3 sp = cam.WorldToScreenPoint(enemy.transform.position);
                if (sp.z <= 0f) continue;

                float x = sp.x;
                float y = Screen.height - sp.y;
                float dist = Vector3.Distance(playerFlight.transform.position, enemy.transform.position);
                bool isLockedTarget = playerWeapons != null && playerWeapons.LockedTarget == enemy;
                bool fullLock = isLockedTarget && playerWeapons.IsMissileLocked;

                Color boxColor = fullLock
                    ? new Color(1f, 0.22f, 0.18f, 0.95f)
                    : (isLockedTarget ? new Color(1f, 0.82f, 0.2f, 0.95f) : new Color(0.22f, 1f, 0.58f, 0.85f));

                float sz = isLockedTarget ? 28f : 20f;
                DrawBoxOutline(new Rect(x - sz * 0.5f, y - sz * 0.5f, sz, sz), 2f, boxColor);

                string tag = fullLock
                    ? $"{enemy.displayName} [{dist:0}m] LOCKED"
                    : (isLockedTarget ? $"{enemy.displayName} [{dist:0}m] {playerWeapons.LockProgress * 100f:0}%" : $"{enemy.displayName} {dist:0}m");
                GUI.Label(new Rect(x - 75, y + sz * 0.5f + 2, 160, 20), tag, _smallStyle);

                // Draw ballistic lead reticle for locked target
                if (isLockedTarget && dist < 1200f)
                {
                    Vector3 lp = cam.WorldToScreenPoint(playerWeapons.LeadPoint);
                    if (lp.z > 0f)
                    {
                        float lx = lp.x;
                        float ly = Screen.height - lp.y;
                        DrawBoxOutline(new Rect(lx - 10, ly - 10, 20, 20), 2f, new Color(1f, 0.9f, 0.2f, 0.9f));
                        DrawRect(new Rect(lx - 2, ly - 2, 4, 4), new Color(1f, 0.9f, 0.2f, 0.9f));
                    }
                }
            }
        }

        private void DrawRadar(Rect r)
        {
            DrawRect(r, new Color(0.02f, 0.08f, 0.05f, 0.78f));
            Color green = new Color(0.22f, 1f, 0.58f, 0.7f);
            DrawBoxOutline(r, 2f, green);

            Vector2 center = r.center;
            // Cross lines
            DrawRect(new Rect(r.x, center.y, r.width, 1), new Color(0.22f, 1f, 0.58f, 0.25f));
            DrawRect(new Rect(center.x, r.y, 1, r.height), new Color(0.22f, 1f, 0.58f, 0.25f));
            // Player pip
            DrawRect(new Rect(center.x - 3, center.y - 3, 6, 6), Color.white);

            if (battleManager == null || playerFlight == null) return;
            float radarRange = 2200f;
            float radius = r.width * 0.45f;
            float yawRad = playerFlight.transform.eulerAngles.y * Mathf.Deg2Rad;
            float cosY = Mathf.Cos(yawRad);
            float sinY = Mathf.Sin(yawRad);

            foreach (AircraftHealth enemy in battleManager.ActiveEnemies)
            {
                if (enemy == null || !enemy.IsAlive) continue;
                Vector3 delta = enemy.transform.position - playerFlight.transform.position;
                float rx = delta.x * cosY - delta.z * sinY;
                float rz = delta.x * sinY + delta.z * cosY;

                Vector2 blip = new Vector2(rx / radarRange, -rz / radarRange);
                if (blip.magnitude > 1f) blip.Normalize();

                Vector2 pt = center + blip * radius;
                bool locked = playerWeapons != null && playerWeapons.LockedTarget == enemy;
                DrawRect(new Rect(pt.x - 3, pt.y - 3, 6, 6), locked ? Color.yellow : new Color(1f, 0.25f, 0.2f));
            }
        }

        private void DrawBar(Rect r, float pct, Color fill)
        {
            DrawRect(r, new Color(0.12f, 0.16f, 0.14f, 0.9f));
            DrawRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(pct), r.height), fill);
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }

        private void DrawBoxOutline(Rect r, float t, Color c)
        {
            DrawRect(new Rect(r.x, r.y, r.width, t), c);
            DrawRect(new Rect(r.x, r.yMax - t, r.width, t), c);
            DrawRect(new Rect(r.x, r.y, t, r.height), c);
            DrawRect(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        private static string Cardinal(float deg)
        {
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return dirs[Mathf.RoundToInt(deg / 45f) % 8];
        }
    }
}
