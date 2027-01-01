using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.Systems
{
    public enum PowerUpKind { Speed, Shield, SuperJump, DoubleMoney, SlowMotion }

    public class PowerUpPickup : MonoBehaviour
    {
        public PowerUpKind kind;
        private void Update() => transform.Rotate(0f, 95f * Time.deltaTime, 0f, Space.World);
        private void OnTriggerEnter(Collider other)
        {
            var p = other.GetComponentInParent<PlayerController>();
            if (p == null) return;
            PowerUpSystem.Instance?.Activate(kind, p);
            Destroy(gameObject);
        }
    }

    public class PowerUpSystem : MonoBehaviour
    {
        public static PowerUpSystem Instance { get; private set; }
        public bool DoubleMoneyActive => _doubleMoneyTimer > 0f;
        public string ActiveBanner { get; private set; } = "";

        private float _speedTimer, _jumpTimer, _doubleMoneyTimer, _slowTimer;
        private PlayerController _player;

        public void Initialize(PlayerController player, List<Vector3> spots)
        {
            Instance = this;
            _player = player;
            var root = new GameObject("PowerUps").transform;
            root.SetParent(transform, false);

            PowerUpKind[] kinds = { PowerUpKind.Speed, PowerUpKind.Shield, PowerUpKind.SuperJump, PowerUpKind.DoubleMoney, PowerUpKind.SlowMotion };
            Color[] cols = { Palette.AccentMarigold, Palette.ArmourBlue, Palette.SafehouseGreen, Palette.StaminaYellow, Palette.WallIndigo };

            for (int i = 0; i < kinds.Length; i++)
            {
                Vector3 pos = spots.Count > 0 ? spots[i % spots.Count] + new Vector3(3f, 1.2f, 2f) : new Vector3(i * 12f, 1.2f, 12f);
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"PowerUp_{kinds[i]}";
                go.transform.SetParent(root, false);
                go.transform.position = pos;
                go.transform.localScale = Vector3.one * 0.85f;
                go.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(cols[i], 0.6f, 0f, true);
                go.GetComponent<BoxCollider>().isTrigger = true;
                var pk = go.AddComponent<PowerUpPickup>();
                pk.kind = kinds[i];
            }
        }

        public void Activate(PowerUpKind kind, PlayerController p)
        {
            AudioManager.Instance?.PlayIntroChime();
            switch (kind)
            {
                case PowerUpKind.Speed: _speedTimer = 14f; p.runSpeed = 16f; ActiveBanner = "SPEED BOOST!"; break;
                case PowerUpKind.Shield: p.armour = p.maxArmour; ActiveBanner = "SHIELD FULL!"; break;
                case PowerUpKind.SuperJump: _jumpTimer = 14f; p.jumpHeight = 4.2f; ActiveBanner = "SUPER JUMP!"; break;
                case PowerUpKind.DoubleMoney: _doubleMoneyTimer = 25f; ActiveBanner = "2X MONEY!"; break;
                case PowerUpKind.SlowMotion: _slowTimer = 8f; Time.timeScale = 0.55f; ActiveBanner = "SLOW MOTION!"; break;
            }
        }

        private void Update()
        {
            if (_speedTimer > 0f) { _speedTimer -= Time.unscaledDeltaTime; if (_speedTimer <= 0f && _player != null) _player.runSpeed = 9.5f; }
            if (_jumpTimer > 0f) { _jumpTimer -= Time.unscaledDeltaTime; if (_jumpTimer <= 0f && _player != null) _player.jumpHeight = 1.65f; }
            if (_doubleMoneyTimer > 0f) _doubleMoneyTimer -= Time.unscaledDeltaTime;
            if (_slowTimer > 0f) { _slowTimer -= Time.unscaledDeltaTime; if (_slowTimer <= 0f) Time.timeScale = 1f; }
            if (_speedTimer <= 0f && _jumpTimer <= 0f && _doubleMoneyTimer <= 0f && _slowTimer <= 0f) ActiveBanner = "";
        }
    }
}
