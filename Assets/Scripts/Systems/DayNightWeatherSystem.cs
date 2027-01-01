using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    /// <summary>
    /// Phase 5 Dynamic Day/Night Cycle + Monsoon Rain Weather + Phase 6 Zombie Nights!
    /// </summary>
    public class DayNightWeatherSystem : MonoBehaviour
    {
        public static DayNightWeatherSystem Instance { get; private set; }
        public float timeOfDayHours = 16.5f; // Warm golden afternoon start
        public bool autoAdvanceTime = true;
        public bool isRaining;
        public bool zombieNightActive;

        private Light _sun;
        private Transform _rainRoot;
        private readonly List<Transform> _rainDrops = new List<Transform>();
        private PlayerController _player;
        private float _zombieTimer;
        private Transform _zombieRoot;

        public void Initialize(PlayerController player)
        {
            Instance = this;
            _player = player;
            var sunGo = GameObject.Find("SunLight_Directional");
            if (sunGo != null) _sun = sunGo.GetComponent<Light>();
            BuildRainPool();
            _zombieRoot = new GameObject("ZombiesRoot").transform;
            _zombieRoot.SetParent(transform, false);
        }

        private void BuildRainPool()
        {
            _rainRoot = new GameObject("MonsoonRain").transform;
            _rainRoot.SetParent(transform, false);
            var mat = Palette.CreateMaterial(Palette.ArmourBlue, 0.7f, 0f, true);
            for (int i = 0; i < 40; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                d.transform.SetParent(_rainRoot, false);
                d.transform.localScale = new Vector3(0.06f, 1.4f, 0.06f);
                d.GetComponent<Renderer>().sharedMaterial = mat;
                Destroy(d.GetComponent<Collider>());
                _rainDrops.Add(d.transform);
            }
            _rainRoot.gameObject.SetActive(false);
        }

        public void SetTime(float hours) { timeOfDayHours = Mathf.Repeat(hours, 24f); }
        public void SetRain(bool rain) { isRaining = rain; if (_rainRoot != null) _rainRoot.gameObject.SetActive(rain); }
        public void ToggleZombieNight(bool active)
        {
            zombieNightActive = active;
            if (active) SetTime(22.5f);
            else if (_zombieRoot != null)
            {
                for (int i = _zombieRoot.childCount - 1; i >= 0; i--)
                    Destroy(_zombieRoot.GetChild(i).gameObject);
            }
        }

        private void Update()
        {
            if (autoAdvanceTime)
                timeOfDayHours = Mathf.Repeat(timeOfDayHours + Time.deltaTime * 0.05f, 24f);

            bool isNight = timeOfDayHours < 5.5f || timeOfDayHours > 19.5f;
            float sunPitch = Mathf.Lerp(-20f, 75f, Mathf.Sin((timeOfDayHours - 6f) / 12f * Mathf.PI));

            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(Mathf.Clamp(sunPitch, 8f, 75f), -42f, 0f);
                _sun.intensity = isNight ? 0.32f : (isRaining ? 0.85f : 1.45f);
                _sun.color = isNight ? Palette.ArmourBlue : (timeOfDayHours > 16f ? Palette.SunWarm : Palette.TextPrimary);
            }

            RenderSettings.fogColor = isNight ? Palette.Hex("#161C2E") : (isRaining ? Palette.ShadowSlate : Palette.SkyHorizon);

            if (isRaining && _player != null && _rainRoot != null)
            {
                Vector3 center = _player.transform.position;
                foreach (var drop in _rainDrops)
                {
                    drop.position += Vector3.down * (26f * Time.deltaTime);
                    if (drop.position.y < 0f || Vector3.Distance(drop.position, center) > 32f)
                    {
                        drop.position = center + new Vector3(Random.Range(-22f, 22f), Random.Range(10f, 24f), Random.Range(-22f, 22f));
                    }
                }
            }

            if ((isNight || zombieNightActive) && zombieNightActive && _player != null)
            {
                _zombieTimer -= Time.deltaTime;
                if (_zombieTimer <= 0f && _zombieRoot.childCount < 6)
                {
                    _zombieTimer = 6f;
                    Vector2 off = Random.insideUnitCircle.normalized * Random.Range(18f, 28f);
                    NPCSpawner.SpawnOne(_zombieRoot, _player.transform.position + new Vector3(off.x, 0.2f, off.y),
                        new List<Vector3> { _player.transform.position }, _player, false, true, false, _zombieRoot.childCount);
                }
            }
        }
    }
}
