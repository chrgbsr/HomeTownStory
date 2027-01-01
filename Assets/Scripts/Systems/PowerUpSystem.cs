using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    public enum PowerUpKind
    {
        ClearWantedStar,
        HealthMedkit,
        ArmourVest,
        AmmoCrate,
        Speed,
        Shield,
        SuperJump,
        DoubleMoney,
        SlowMotion
    }

    public class PowerUpPickup : MonoBehaviour
    {
        public PowerUpKind kind;
        public Vector3 basePosition;
        private bool _collected;

        private void Update()
        {
            if (_collected) return;
            transform.Rotate(0f, 95f * Time.deltaTime, 0f, Space.World);
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 2.8f) * 0.28f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            var p = other.GetComponentInParent<PlayerController>();
            if (p == null) return;
            _collected = true;
            PowerUpSystem.Instance?.Activate(kind, p);
            gameObject.SetActive(false);
            Invoke(nameof(Respawn), 40f);
        }

        private void Respawn()
        {
            _collected = false;
            gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Generous town-wide Power-Ups including:
    /// - 8x Golden Wanted-Star Reducers (collect -> -1 Wanted Star instantly!)
    /// - Health Medkits, Armour Vests, Ammo Crates
    /// - Speed, Shield, Super Jump, 2x Money, Slow Motion
    /// </summary>
    public class PowerUpSystem : MonoBehaviour
    {
        public static PowerUpSystem Instance { get; private set; }
        public bool DoubleMoneyActive => _doubleMoneyTimer > 0f;
        public string ActiveBanner { get; private set; } = "";

        private float _speedTimer, _jumpTimer, _doubleMoneyTimer, _slowTimer, _bannerTimer;
        private PlayerController _player;

        public void Initialize(PlayerController player, List<Vector3> spots)
        {
            Instance = this;
            _player = player;
            var root = new GameObject("PowerUps").transform;
            root.SetParent(transform, false);

            // 8 dedicated Wanted-Clearing Star locations spread across Kushalgarh!
            Vector3[] starSpots = {
                new Vector3(14f, 1.3f, 8f), new Vector3(-24f, 1.3f, -20f),
                new Vector3(54f, 1.3f, 38f), new Vector3(-62f, 1.3f, 44f),
                new Vector3(68f, 1.3f, -52f), new Vector3(-76f, 1.3f, -64f),
                new Vector3(120f, 1.3f, 80f), new Vector3(140f, 1.3f, -95f)
            };
            foreach (var sp in starSpots)
                SpawnPickup(root, PowerUpKind.ClearWantedStar, sp);

            PowerUpKind[] otherKinds = {
                PowerUpKind.HealthMedkit, PowerUpKind.ArmourVest, PowerUpKind.AmmoCrate,
                PowerUpKind.Speed, PowerUpKind.Shield, PowerUpKind.SuperJump,
                PowerUpKind.DoubleMoney, PowerUpKind.SlowMotion,
                PowerUpKind.HealthMedkit, PowerUpKind.ArmourVest
            };

            for (int i = 0; i < otherKinds.Length; i++)
            {
                Vector3 pos = spots.Count > 0
                    ? spots[i % spots.Count] + new Vector3(Random.Range(-5f, 5f), 1.3f, Random.Range(-5f, 5f))
                    : new Vector3((i - 5) * 18f, 1.3f, 14f);
                SpawnPickup(root, otherKinds[i], pos);
            }
        }

        private void SpawnPickup(Transform parent, PowerUpKind kind, Vector3 pos)
        {
            Color col = kind == PowerUpKind.ClearWantedStar ? Palette.AccentMarigold
                      : kind == PowerUpKind.HealthMedkit    ? Palette.SafehouseGreen
                      : kind == PowerUpKind.ArmourVest      ? Palette.ArmourBlue
                      : kind == PowerUpKind.AmmoCrate       ? Palette.WallTerracotta
                      : kind == PowerUpKind.Speed           ? Palette.StaminaYellow
                      : kind == PowerUpKind.Shield          ? Palette.ArmourBlue
                      : kind == PowerUpKind.SuperJump       ? Palette.SafehouseGreen
                      : kind == PowerUpKind.DoubleMoney     ? Palette.AccentMarigold
                      :                                       Palette.WallIndigo;

            string label = kind == PowerUpKind.ClearWantedStar ? "★ -1 WANTED"
                         : kind == PowerUpKind.HealthMedkit    ? "+HP"
                         : kind == PowerUpKind.ArmourVest      ? "+ARMOUR"
                         : kind == PowerUpKind.AmmoCrate       ? "+AMMO"
                         :                                       kind.ToString().ToUpperInvariant();

            var holder = new GameObject($"PowerUp_{kind}");
            holder.transform.SetParent(parent, false);
            holder.transform.position = pos;

            var bc = holder.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = Vector3.one * 1.4f;

            var mat = Palette.CreateMaterial(col, 0.75f, 0.1f, true);
            if (kind == PowerUpKind.ClearWantedStar)
            {
                // Distinct floating golden star-cross shape!
                ShapeBlock(holder.transform, Vector3.zero, new Vector3(1.1f, 0.36f, 0.36f), mat, 0f);
                ShapeBlock(holder.transform, Vector3.zero, new Vector3(0.36f, 1.1f, 0.36f), mat, 0f);
                ShapeBlock(holder.transform, Vector3.zero, new Vector3(0.95f, 0.32f, 0.32f), mat, 45f);
            }
            else
            {
                ShapeBlock(holder.transform, Vector3.zero, Vector3.one * 0.85f, mat, 0f);
            }

            BillboardLabel.Attach(holder.transform, label, 1.25f, col, 32f);

            var pk = holder.AddComponent<PowerUpPickup>();
            pk.kind = kind;
            pk.basePosition = pos;
        }

        private static void ShapeBlock(Transform p, Vector3 lp, Vector3 sc, Material m, float rotZ)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.transform.SetParent(p, false);
            c.transform.localPosition = lp;
            c.transform.localScale = sc;
            c.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            c.GetComponent<Renderer>().sharedMaterial = m;
            Destroy(c.GetComponent<Collider>());
        }

        public void Activate(PowerUpKind kind, PlayerController p)
        {
            _bannerTimer = 3.2f;
            switch (kind)
            {
                case PowerUpKind.ClearWantedStar:
                    AudioManager.Instance?.PlayStarPickup();
                    WantedSystem.Instance?.ReduceWantedStar();
                    ActiveBanner = "★ -1 WANTED LEVEL!";
                    break;
                case PowerUpKind.HealthMedkit:
                    AudioManager.Instance?.PlayIntroChime();
                    p.health = Mathf.Min(p.maxHealth, p.health + 50f);
                    ActiveBanner = "+50 HEALTH!";
                    break;
                case PowerUpKind.ArmourVest:
                    AudioManager.Instance?.PlayIntroChime();
                    p.armour = Mathf.Min(p.maxArmour, p.armour + 50f);
                    ActiveBanner = "+50 ARMOUR!";
                    break;
                case PowerUpKind.AmmoCrate:
                    AudioManager.Instance?.PlayClick();
                    if (WeaponSystem.Instance != null)
                        foreach (var w in WeaponSystem.Instance.OwnedWeapons)
                            if (w != WeaponKind.Fist)
                                WeaponSystem.Instance.Ammo[w] = (WeaponSystem.Instance.Ammo.ContainsKey(w) ? WeaponSystem.Instance.Ammo[w] : 0) + 40;
                    ActiveBanner = "+40 AMMO!";
                    break;
                case PowerUpKind.Speed:
                    AudioManager.Instance?.PlayIntroChime();
                    _speedTimer = 14f; p.runSpeed = 16f; ActiveBanner = "SPEED BOOST!";
                    break;
                case PowerUpKind.Shield:
                    AudioManager.Instance?.PlayIntroChime();
                    p.armour = p.maxArmour; ActiveBanner = "SHIELD FULL!";
                    break;
                case PowerUpKind.SuperJump:
                    AudioManager.Instance?.PlayIntroChime();
                    _jumpTimer = 14f; p.jumpHeight = 4.2f; ActiveBanner = "SUPER JUMP!";
                    break;
                case PowerUpKind.DoubleMoney:
                    AudioManager.Instance?.PlayIntroChime();
                    _doubleMoneyTimer = 25f; ActiveBanner = "2X MONEY!";
                    break;
                case PowerUpKind.SlowMotion:
                    AudioManager.Instance?.PlayIntroChime();
                    _slowTimer = 8f; Time.timeScale = 0.55f; ActiveBanner = "SLOW MOTION!";
                    break;
            }
        }

        private void Update()
        {
            if (_speedTimer > 0f) { _speedTimer -= Time.unscaledDeltaTime; if (_speedTimer <= 0f && _player != null) _player.runSpeed = 9.5f; }
            if (_jumpTimer > 0f) { _jumpTimer -= Time.unscaledDeltaTime; if (_jumpTimer <= 0f && _player != null) _player.jumpHeight = 1.65f; }
            if (_doubleMoneyTimer > 0f) _doubleMoneyTimer -= Time.unscaledDeltaTime;
            if (_slowTimer > 0f) { _slowTimer -= Time.unscaledDeltaTime; if (_slowTimer <= 0f) Time.timeScale = 1f; }
            if (_bannerTimer > 0f) { _bannerTimer -= Time.unscaledDeltaTime; if (_bannerTimer <= 0f) ActiveBanner = ""; }
        }
    }
}