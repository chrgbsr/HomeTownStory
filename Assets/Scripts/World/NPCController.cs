using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    /// <summary>
    /// Physics-enabled townsfolk NPCs with:
    /// - Real Rigidbody + CapsuleCollider (reacts to punches, weapons, vehicles!)
    /// - Knockback tumble, cartoon star sparks, recovery, and ₹ cash drops
    /// - Authentic Hindi speech bubbles when approached, punched, or honked at
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class NPCWalker : MonoBehaviour
    {
        public Vector3 targetPoint;
        public float walkSpeed = 2.6f;
        public float pauseTimer;
        public float health = 60f;
        public bool isPolice;
        public bool isZombie;
        public bool isBoss;
        public VoxelCharacterBuilder visual;
        public List<Vector3> waypoints;
        public PlayerController playerRef;

        private Rigidbody _rb;
        private float _phase;
        private int _wpIndex;
        private float _stunTimer;
        private float _speechTimer;
        private TextMesh _speechBubble;
        private float _attackCooldown;
        private bool _isDead;

        private static readonly string[] FriendlyHindi =
        {
            "Namaste bhai!", "Chai garam hai!", "Aaj mausam mast hai!",
            "Shreenath Computers aage hai!", "Bazaar mein bheed hai!",
            "Kya mast gaadi hai!", "Kushalgarh ki shaan!", "Ram Ram ji!",
            "Stadium chalte hain!", "Thanda pani piyoge?"
        };

        private static readonly string[] HitHindi =
        {
            "Arre bhai kya kar raha hai!", "Bachao! Police bulao!",
            "Mera haath toot gaya!", "Dhyan se dekh ke chal!",
            "Arre baap re!", "Bhaago yahan se!"
        };

        private static readonly string[] PoliceHindi =
        {
            "Ruk ja! Haath upar!", "Police pakad legi!", "Gadi roko!"
        };

        private static readonly string[] ZombieHindi =
        {
            "Brrrr... chai chahiye!", "Grrrr... bhaago!", "Brainsss!"
        };

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = isBoss ? 140f : 65f;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            var col = GetComponent<CapsuleCollider>();
            col.height = 1.85f;
            col.radius = 0.36f;
            col.center = new Vector3(0f, 0.92f, 0f);
        }

        private void Start()
        {
            _phase = Random.Range(0f, 6.28f);
            if (waypoints != null && waypoints.Count > 0)
            {
                _wpIndex = Random.Range(0, waypoints.Count);
                targetPoint = waypoints[_wpIndex];
            }

            // Floating Hindi dialogue bubble
            var go = new GameObject("HindiSpeech");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, isBoss ? 3.2f : 2.5f, 0f);
            _speechBubble = go.AddComponent<TextMesh>();
            _speechBubble.fontSize = 32;
            _speechBubble.characterSize = 0.14f;
            _speechBubble.fontStyle = FontStyle.Bold;
            _speechBubble.anchor = TextAnchor.MiddleCenter;
            _speechBubble.color = Palette.AccentMarigold;
            _speechBubble.text = "";
        }

        public void SayHindi(string line, float duration = 2.6f)
        {
            if (_speechBubble == null) return;
            _speechBubble.text = line;
            _speechTimer = duration;
        }

        public void TakeHit(float damage, Vector3 launchVelocity, bool raiseWanted = true)
        {
            if (_isDead) return;
            health -= damage;
            _stunTimer = 1.4f;
            _rb.constraints = RigidbodyConstraints.None;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = launchVelocity;
#else
            _rb.velocity = launchVelocity;
#endif
            _rb.angularVelocity = new Vector3(Random.Range(-6f, 6f), Random.Range(-3f, 3f), Random.Range(-6f, 6f));

            AudioManager.Instance?.PlayCrash(0.32f);
            if (!isZombie && !isBoss && !isPolice)
            {
                SayHindi(HitHindi[Random.Range(0, HitHindi.Length)], 2.8f);
                if (raiseWanted)
                    HomeTownStory.Systems.WantedSystem.Instance?.AddHeat(1f);
            }
            else if (isPolice)
            {
                SayHindi(PoliceHindi[Random.Range(0, PoliceHindi.Length)], 2.2f);
                if (raiseWanted)
                    HomeTownStory.Systems.WantedSystem.Instance?.AddHeat(1.5f);
            }

            if (health <= 0f)
            {
                _isDead = true;
                int reward = isBoss ? 2500 : (isZombie ? 120 : Random.Range(25, 95));
                SaveManager.Data.money += reward;
                if (isBoss) HomeTownStory.Systems.MissionManager.Instance?.NotifyBossDefeated();
                if (isZombie) HomeTownStory.Systems.MissionManager.Instance?.NotifyZombieDefeated();
                Destroy(gameObject, 2.2f);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            var veh = collision.collider.GetComponentInParent<HomeTownStory.Vehicles.VehicleBase>();
            if (veh != null && veh.CurrentSpeedKmh > 14f)
            {
                Vector3 dir = (transform.position - veh.transform.position).normalized + Vector3.up * 0.65f;
                TakeHit(veh.CurrentSpeedKmh * 0.9f, dir * Mathf.Clamp(veh.CurrentSpeedKmh * 0.25f, 5f, 14f));
            }
        }

        private void Update()
        {
            if (_speechBubble != null && _speechTimer > 0f)
            {
                _speechTimer -= Time.deltaTime;
                var cam = Camera.main;
                if (cam != null)
                    _speechBubble.transform.rotation = Quaternion.LookRotation(_speechBubble.transform.position - cam.transform.position);
                if (_speechTimer <= 0f) _speechBubble.text = "";
            }

            if (_isDead) return;

            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                if (_stunTimer <= 0f)
                {
                    // Stand back up smoothly
                    float yaw = transform.eulerAngles.y;
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    transform.position = new Vector3(transform.position.x, Mathf.Max(0.1f, transform.position.y), transform.position.z);
                    _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                    _rb.angularVelocity = Vector3.zero;
                }
                return;
            }

            // Friendly nearby Hindi greeting
            if (playerRef != null && _speechTimer <= 0f && !isPolice && !isZombie && !isBoss)
            {
                float dp = Vector3.Distance(transform.position, playerRef.transform.position);
                if (dp < 6.5f && Random.value < 0.004f)
                    SayHindi(FriendlyHindi[Random.Range(0, FriendlyHindi.Length)], 2.8f);
            }

            // Police / Zombie / Boss chase player
            bool chasing = (isZombie || isBoss || (isPolice && HomeTownStory.Systems.WantedSystem.Instance != null && HomeTownStory.Systems.WantedSystem.Instance.Stars > 0)) && playerRef != null;
            if (chasing)
            {
                Vector3 toP = playerRef.transform.position - transform.position;
                toP.y = 0f;
                float dp = toP.magnitude;
                if (dp > 2.0f)
                {
                    float chaseSpd = isBoss ? 4.8f : (isPolice ? 5.2f : 3.1f);
                    Vector3 d = toP / dp;
                    MoveToward(d, chaseSpd);
                }
                else
                {
                    _attackCooldown -= Time.deltaTime;
                    if (_attackCooldown <= 0f)
                    {
                        _attackCooldown = isBoss ? 1.0f : 1.3f;
                        if (isZombie) SayHindi(ZombieHindi[Random.Range(0, ZombieHindi.Length)], 1.8f);
                        playerRef.ApplyDamage(isBoss ? 14f : (isPolice ? 8f : 7f));
                    }
                }
                AnimateWalk();
                return;
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                AnimateIdle();
                return;
            }

            Vector3 to = targetPoint - transform.position; to.y = 0f;
            float dist = to.magnitude;
            if (dist < 2.8f)
            {
                pauseTimer = Random.Range(1.2f, 3.8f);
                if (waypoints != null && waypoints.Count > 0)
                {
                    _wpIndex = (_wpIndex + Random.Range(1, waypoints.Count)) % waypoints.Count;
                    targetPoint = waypoints[_wpIndex] + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                }
                return;
            }

            MoveToward(to / dist, walkSpeed);
            AnimateWalk();
        }

        private void MoveToward(Vector3 dir, float spd)
        {
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = new Vector3(dir.x * spd, _rb.linearVelocity.y, dir.z * spd);
#else
            _rb.velocity = new Vector3(dir.x * spd, _rb.velocity.y, dir.z * spd);
#endif
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
        }

        private void AnimateWalk()
        {
            if (visual == null) return;
            _phase += Time.deltaTime * 7.8f;
            float s = Mathf.Sin(_phase) * 30f;
            if (visual.LeftLegPivot != null) visual.LeftLegPivot.localRotation = Quaternion.Euler(s, 0f, 0f);
            if (visual.RightLegPivot != null) visual.RightLegPivot.localRotation = Quaternion.Euler(-s, 0f, 0f);
            if (visual.LeftArmPivot != null) visual.LeftArmPivot.localRotation = Quaternion.Euler(-s * 0.7f, 0f, 4f);
            if (visual.RightArmPivot != null) visual.RightArmPivot.localRotation = Quaternion.Euler(s * 0.7f, 0f, -4f);
        }

        private void AnimateIdle()
        {
            if (visual == null) return;
            if (visual.LeftLegPivot != null) visual.LeftLegPivot.localRotation = Quaternion.Lerp(visual.LeftLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            if (visual.RightLegPivot != null) visual.RightLegPivot.localRotation = Quaternion.Lerp(visual.RightLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        }
    }

    public static class NPCSpawner
    {
        public static Transform SpawnTownNPCs(Transform parent, List<Vector3> publicSpots, PlayerController player, int count = 26)
        {
            var root = new GameObject("TownNPCs").transform;
            root.SetParent(parent, false);
            if (publicSpots == null || publicSpots.Count == 0) return root;

            for (int i = 0; i < count; i++)
            {
                Vector3 spawn = publicSpots[i % publicSpots.Count] + new Vector3(Random.Range(-6f, 6f), 0.1f, Random.Range(-6f, 6f));
                SpawnOne(root, spawn, publicSpots, player, false, false, false, i);
            }
            return root;
        }

        public static NPCWalker SpawnOne(Transform parent, Vector3 pos, List<Vector3> waypoints, PlayerController player, bool isPolice, bool isZombie, bool isBoss, int seed)
        {
            var go = new GameObject(isBoss ? "BossVillain" : isZombie ? $"Zombie_{seed}" : isPolice ? $"Police_{seed}" : $"NPC_{seed}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var vis = go.AddComponent<VoxelCharacterBuilder>();
            var data = new CharacterCustomizationData
            {
                skinColorIndex = isZombie ? 3 : Random.Range(0, Palette.SkinTones.Length),
                hairStyleIndex = Random.Range(0, 5),
                hairColorIndex = Random.Range(0, 4),
                shirtColorIndex = isBoss ? 2 : isPolice ? 1 : isZombie ? 3 : Random.Range(0, Palette.ClothingColors.Length),
                pantsColorIndex = isPolice ? 8 : isBoss ? 8 : Random.Range(0, Palette.ClothingColors.Length),
                shoeColorIndex = Random.Range(0, Palette.ShoeColors.Length),
                accessoryIndex = isPolice ? 1 : isBoss ? 3 : (Random.value < 0.35f ? 2 : (Random.value < 0.5f ? 1 : 0)),
                bodyScale = isBoss ? 1.45f : Random.Range(0.92f, 1.06f)
            };
            vis.Build(data);

            var walker = go.AddComponent<NPCWalker>();
            walker.visual = vis;
            walker.waypoints = waypoints;
            walker.playerRef = player;
            walker.isPolice = isPolice;
            walker.isZombie = isZombie;
            walker.isBoss = isBoss;
            walker.health = isBoss ? 400f : isPolice ? 90f : isZombie ? 50f : 60f;
            walker.walkSpeed = Random.Range(2.0f, 3.1f);
            return walker;
        }
    }
}
