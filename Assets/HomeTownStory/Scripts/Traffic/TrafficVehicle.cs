using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.World;

namespace HomeTownStory.Traffic
{
    /// <summary>
    /// Lightweight pooled lane-following traffic vehicle (keeps LEFT per India rules).
    /// Brakes for obstacles/player, honks softly at blockers (triggering NPC NoiseEvent),
    /// slows in monsoon rain, and uses stuck timers (5s reverse/repath, 15s off-camera recycle).
    /// </summary>
    public class TrafficVehicle : MonoBehaviour, IPoolable
    {
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Light[] headlights;

        public bool NeedsRecycle { get; private set; }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly MaterialPropertyBlock PropBlock = new MaterialPropertyBlock();

        private TrafficConfig _config;
        private TownRegionData _region;
        private Vector2[] _roadPoints;
        private int _segIndex;
        private int _dir; // +1 forward, -1 backward along polyline
        private float _cruiseSpeed;
        private float _currentSpeed;
        private float _stuckTimer;
        private float _totalStuckTimer;
        private float _hornCooldown;
        private float _laneOffset;

        public void Wire(Renderer body, Light[] headLights)
        {
            bodyRenderer = body;
            headlights = headLights;
        }

        public void OnSpawnedFromPool()
        {
            NeedsRecycle = false;
            _currentSpeed = 0f;
            _stuckTimer = 0f;
            _totalStuckTimer = 0f;
            _hornCooldown = 0f;
        }

        public void OnReturnedToPool()
        {
            _roadPoints = null;
            NeedsRecycle = false;
        }

        public void Launch(
            Vector2[] points,
            int startIndex,
            int direction,
            float targetSpeed,
            Color tint,
            TrafficConfig cfg,
            TownRegionData region)
        {
            _roadPoints = points;
            _segIndex = Mathf.Clamp(startIndex, 0, Mathf.Max(0, points.Length - 2));
            _dir = direction >= 0 ? 1 : -1;
            _cruiseSpeed = targetSpeed;
            _currentSpeed = targetSpeed * 0.6f;
            _config = cfg;
            _region = region;
            _laneOffset = cfg.laneOffsetMeters;

            if (bodyRenderer != null)
            {
                PropBlock.Clear();
                PropBlock.SetColor(BaseColorId, tint);
                PropBlock.SetColor(ColorId, tint);
                bodyRenderer.SetPropertyBlock(PropBlock);
            }

            Vector3 startPos = GetLaneTargetPos(_segIndex);
            int nextIdx = Mathf.Clamp(_segIndex + _dir, 0, _roadPoints.Length - 1);
            Vector3 nextPos = GetLaneTargetPos(nextIdx);
            Vector3 fwd = nextPos - startPos; fwd.y = 0f;
            transform.position = startPos;
            if (fwd.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
        }

        private void Update()
        {
            if (_config == null || _roadPoints == null || _roadPoints.Length < 2) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            float dt = Time.deltaTime;
            if (_hornCooldown > 0f) _hornCooldown -= dt;

            // Headlights turn on automatically at night or during heavy rain/fog
            bool lightsOn = (TimeManager.Instance != null && TimeManager.Instance.IsNight)
                         || (WeatherManager.Instance != null && WeatherManager.Instance.IsRaining);
            if (headlights != null)
                foreach (var l in headlights) if (l != null) l.enabled = lightsOn;

            int nextIdx = _segIndex + _dir;
            if (nextIdx < 0 || nextIdx >= _roadPoints.Length)
            {
                // Clean U-turn at road endpoint
                _dir = -_dir;
                nextIdx = Mathf.Clamp(_segIndex + _dir, 0, _roadPoints.Length - 1);
            }

            Vector3 target = GetLaneTargetPos(nextIdx);
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist < 2.2f)
            {
                _segIndex = nextIdx;
                return;
            }

            Vector3 dirNorm = toTarget / dist;
            float weatherFactor = (WeatherManager.Instance != null && WeatherManager.Instance.IsRaining)
                ? _config.rainSpeedMultiplier
                : 1.0f;
            float desiredSpeed = _cruiseSpeed * weatherFactor;

            // Forward obstacle detection (player, other traffic, NPCs)
            bool blocked = false;
            Vector3 rayOrigin = transform.position + Vector3.up * 0.9f + transform.forward * 1.9f;
            if (Physics.Raycast(rayOrigin, transform.forward, out RaycastHit hit, _config.brakeDistanceMeters))
            {
                if (!hit.collider.isTrigger)
                {
                    if (hit.distance < _config.stopDistanceMeters)
                    {
                        desiredSpeed = 0f;
                        blocked = true;
                    }
                    else
                    {
                        float frac = Mathf.InverseLerp(_config.stopDistanceMeters, _config.brakeDistanceMeters, hit.distance);
                        desiredSpeed *= frac;
                    }
                }
            }

            _currentSpeed = Mathf.MoveTowards(_currentSpeed, desiredSpeed, (blocked ? 14f : 5.5f) * dt);
            transform.position += dirNorm * (_currentSpeed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirNorm, Vector3.up), dt * 5.2f);

            if (_region != null)
            {
                Vector3 p = transform.position;
                p.y = _region.SampleHeight(p.x, p.z) + 0.08f;
                transform.position = p;
            }

            // Anti-glitch stuck handling: honk & wait; flip after 5s; flag recycle after 15s
            if (blocked || _currentSpeed < 0.5f)
            {
                _stuckTimer += dt;
                _totalStuckTimer += dt;
                if (_hornCooldown <= 0f)
                {
                    _hornCooldown = _config.hornCooldownSeconds;
                    EventBus.Publish(new NoiseEvent(transform.position, 16f, "horn"));
                }
                if (_stuckTimer >= _config.stuckRepathSeconds)
                {
                    _stuckTimer = 0f;
                    _dir = -_dir;
                }
                if (_totalStuckTimer >= _config.stuckDespawnSeconds)
                    NeedsRecycle = true;
            }
            else
            {
                _stuckTimer = 0f;
                _totalStuckTimer = 0f;
            }
        }

        private Vector3 GetLaneTargetPos(int idx)
        {
            Vector2 p = _roadPoints[idx];
            int other = Mathf.Clamp(idx + _dir, 0, _roadPoints.Length - 1);
            if (other == idx) other = Mathf.Clamp(idx - _dir, 0, _roadPoints.Length - 1);
            Vector2 segDir = (_roadPoints[other] - p);
            if (segDir.sqrMagnitude < 0.01f) segDir = Vector2.up;
            segDir.Normalize();
            // Keep LEFT relative to travel direction: left normal of (x, z) is (-z, x)
            Vector2 leftOffset = new Vector2(-segDir.y, segDir.x) * _laneOffset;
            Vector2 xz = p + leftOffset;
            float y = _region != null ? _region.SampleHeight(xz.x, xz.y) + 0.08f : 0.08f;
            return new Vector3(xz.x, y, xz.y);
        }
    }
}
