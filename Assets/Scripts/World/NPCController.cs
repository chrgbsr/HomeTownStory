using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    /// <summary>
    /// Detailed physics-enabled NPCs with:
    /// - Real limb-by-limb RAGDOLL tumble physics on knockout (zero gore!)
    /// - REAL spoken Hindi VOICE via Android native offline TTS (NO floating text bubbles!)
    /// - Unmistakable Police uniform + held pistol for Police Officers
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class NPCWalker : MonoBehaviour
    {
        public Vector3 targetPoint;
        public float walkSpeed = 2.6f;
        public float pauseTimer;
        public float health = 60f;
        public bool isPolice;
        public int policeTier = 1; // 1 = wooden stick/lathi cop (1★), 2 = gun cop (2★+)
        public bool isFemale;
        public bool isZombie;
        public bool isBoss;
        public string vendorKind = ""; // "panipuri", "sabzi", "fal", "samosa"
        public VoxelCharacterBuilder visual;
        public List<Vector3> waypoints;
        public PlayerController playerRef;

        private Rigidbody _rb;
        private float _phase;
        private int _wpIndex;
        private float _stunTimer;
        private float _attackCooldown;
        private float _swingAnimTimer;
        private float _voiceCooldown;
        private bool _isDead;

        private static readonly string[] FriendlyHindiMale =
        {
            "अरे भाई, चाय में अदरक कम है आज!",
            "मेरी चप्पल किसने पहनी बे चपड़गंजू?",
            "तेरी गाड़ी का हॉर्न मेरी भैंस से भी तेज़ है!",
            "ओए बकचोदीनाथ, आज कौनसा कांड करके आया है?",
            "श्रीनाथ कंप्यूटर्स पे आज वाई-फाई फ़ास्ट चल रहा है!",
            "अरे रुक जा ढेंचूमल, पहले मेरी सेल्फी तो ले ले!",
            "बाज़ार में आज भीड़ है, समोसा बचा लेना!",
            "अरे झक्कासूर, हीरो लग रहा है तू बिना स्टंट के!",
            "भाई तेरे बाल ऐसे क्यों हैं जैसे बकरी चबा गई हो?",
            "ओए लफंगीलाल, ज़िंदगी में कुछ काम भी करता है क्या?",
            "पहाड़ पे किसने आग लगा दी बे? चाय बना रहे हैं क्या?",
            "वाई-फाई भी गायब है और तेरा दिमाग भी घोंचूमल!",
            "ये घोड़ा है या बिना ब्रेक की स्कॉर्पियो बे?!",
            "अरे भाई रील बनाने आया हूँ, तू फ़्रेम से हट कचरासेठ!",
            "सुना है नल्लेनाथ ने आज फिर पेट्रोल उधार माँगा!"
        };
        private static readonly string[] PanipuriLines =
        {
            "ओए पानीपुरी खा ले बकचोदर, तीखा इतना कि दिमाग खुल जाए!",
            "आजा भाई गोलगप्पे! सूखा भी है, मीठा भी है, और तेरे लिए एक्स्ट्रा बकचोदी भी!",
            "अरे चपड़गंजू, दस की छह! तेरे बाद में पकोड़ेश्वर खड़ा है!",
            "चटनी ऐसी बनायी है कि सास भी तारीफ़ कर दे!"
        };
        private static readonly string[] SabziLines =
        {
            "ताज़ा सब्ज़ी ले लो! आलू ले लो, कांदा ले लो, दिमाग भी थोड़ा सस्ता कर दूँ!",
            "अरे ढेंचूमल, भिंडी ताज़ी है या तेरी किस्मत जैसी सूखी?",
            "धनिया फ्री नहीं मिलेगा बे, आज भाव आसमान पे है!",
            "सब्ज़ी ऐसी कि घरवाली खुश और बकैतीलाल चुप!"
        };
        private static readonly string[] FalLines =
        {
            "ताज़े फल ले लो रे! सेब, केला, आम — खा के बन जा झक्कासूर!",
            "अरे ओए लफंगीलाल, अंगूर मत चख, पैसे निकाल!",
            "तरबूज़ लाल है या तेरा मुँह, आज चेक कर ले!",
            "फल खाओ भाई, वरना डॉक्टर बिल में घर बिकवा देगा!"
        };
        private static readonly string[] SamosaLines =
        {
            "गरमा-गरम समोसा ले लो समोसानंद! चटनी के साथ फुल तबाही!",
            "अरे गप्पूप्रसाद, एक प्लेट समोसा खा और ज्ञान देना बंद कर!",
            "कचौड़ी-समोसा ताज़ा है, वरना कढ़ाई से निकाल के मारूँगा!",
            "शाम की चाय और समोसा — असली टपरीलाल वाली फ़ील!"
        };
        private static readonly string[] FriendlyHindiFemale =
        {
            "अरे ये लड़का किसके घर का है भाई?",
            "बाज़ार में आज धनिया भी महंगा हो गया!",
            "इतनी तेज़ क्यों चला रहे हो, शादी में जाना है क्या?",
            "राम राम सा, आज मौसम बड़ा फिल्मी है!",
            "मेरा फ़ोन चार्जर कहाँ रख दिया रे?",
            "ओए जरा धीरे चलो, चप्पल टूट जाएगी!",
            "देखो देखो, नकली सलमान खान घूम रहा है!",
            "अरे भैया, जरा साइड से निकलो!",
            "ठंड इतनी है कि मेरी बकचोदी भी जम गई!",
            "पहाड़ों पे बैठ के मैगी खाने का अलग ही मज़ा है!"
        };
        private static readonly string[] HitHindiMale =
        {
            "अरे मत मारो भाईसाहब!",
            "ओए कुत्ते कमीने, देख के चल!",
            "तेरी माँ की... रुक जा साले अभी बताता हूँ!",
            "ओए पागल है क्या, मेरा चश्मा टूट गया रे!",
            "बच के निकल बे, पूरा मोहल्ला बुला रहा हूँ!",
            "अरे बाप रे, हड्डी तोड़ दी कमीने!",
            "भाग साले, वरना चप्पल उड़ा के मारूँगा!",
            "ओए हरामखोर, हॉस्पिटल का बिल तू भरेगा?"
        };
        private static readonly string[] HitHindiFemale =
        {
            "अरे मत मारो भाईसाहब, पुलिस बुलाऊँगी!",
            "ओए कुत्ते कमीने, देख के चला कर!",
            "हाय राम, मेरा दुपट्टा खराब कर दिया!",
            "ओए बदतमीज़, तेरा दिमाग घुटने में है क्या?",
            "रुक जा साले, अभी चप्पल निकालती हूँ!"
        };
        private static readonly string[] PoliceHindi =
        {
            "ओए पकड़ इसकी, भागने ना पाए!",
            "रुक जा साले कमीने, आज तेरा चालान कटेगा!",
            "लाठी लाओ रे, ये कुत्ता बहुत तेज़ भाग रहा है!",
            "घेर लो इसको, गाड़ी ठोक दे!",
            "हाथ ऊपर कर बे, वरना सीधा जेल!",
            "ओए भागा क्यों रे, डर गया क्या?"
        };
        private static readonly string[] ZombieHindi =
        {
            "चाय… और समोसा चाहिए!",
            "अरे भाई… मेरी रिचार्ज खत्म हो गई!",
            "साले… मेरा दिमाग मत खा!"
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
        }

        public void SayHindi(string line, float cooldown = 3f)
        {
            if (_voiceCooldown > 0f) return;
            _voiceCooldown = cooldown;
            var persona = isBoss ? VoicePersona.Boss
                        : isZombie ? VoicePersona.Zombie
                        : isPolice ? VoicePersona.Police
                        : isFemale ? VoicePersona.VillagerFemale
                        : VoicePersona.VillagerMale;
            HindiVoiceManager.Instance?.Speak(line, persona, isPolice || isBoss);
        }

        public void TakeHit(float damage, Vector3 launchVelocity, bool raiseWanted = true)
        {
            if (_isDead) return;
            health -= damage;
            _stunTimer = 1.5f;
            _rb.constraints = RigidbodyConstraints.None;
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = launchVelocity;
#else
            _rb.velocity = launchVelocity;
#endif
            _rb.angularVelocity = new Vector3(Random.Range(-8f, 8f), Random.Range(-4f, 4f), Random.Range(-8f, 8f));

            if (!isZombie && !isBoss && !isPolice)
            {
                var hitLines = isFemale ? HitHindiFemale : HitHindiMale;
                SayHindi(hitLines[Random.Range(0, hitLines.Length)], 2.2f);
                // NO wanted level on mere hits — 1★ triggers ONLY when a civilian NPC dies (after ~5–6 punches)!
            }
            else if (isPolice)
            {
                SayHindi(PoliceHindi[Random.Range(0, PoliceHindi.Length)], 2.2f);
                if (raiseWanted) HomeTownStory.Systems.WantedSystem.Instance?.AddHeat(1.0f);
            }

            if (health <= 0f)
            {
                _isDead = true;
                TriggerLimbRagdoll(launchVelocity);
                if (!isZombie && !isBoss && !isPolice && raiseWanted)
                    HomeTownStory.Systems.WantedSystem.Instance?.AddHeat(1.0f); // 1★ case on NPC death!
                int reward = isBoss ? 2500 : (isZombie ? 120 : Random.Range(25, 95));
                SaveManager.Data.money += reward;
                if (isBoss) HomeTownStory.Systems.MissionManager.Instance?.NotifyBossDefeated();
                if (isZombie) HomeTownStory.Systems.MissionManager.Instance?.NotifyZombieDefeated();
                Destroy(gameObject, 3.2f);
            }
        }

        private void TriggerLimbRagdoll(Vector3 force)
        {
            if (visual == null) return;
            Transform[] limbs = { visual.HeadPivot, visual.LeftArmPivot, visual.RightArmPivot, visual.LeftLegPivot, visual.RightLegPivot };
            foreach (var limb in limbs)
            {
                if (limb == null) continue;
                limb.SetParent(null, true);
                var col = limb.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(0.28f, 0.42f, 0.28f);
                var lrb = limb.gameObject.AddComponent<Rigidbody>();
                lrb.mass = 8f;
#if UNITY_6000_0_OR_NEWER
                lrb.linearVelocity = force * Random.Range(0.75f, 1.3f) + new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 3f), Random.Range(-2f, 2f));
#else
                lrb.velocity = force * Random.Range(0.75f, 1.3f) + new Vector3(Random.Range(-2f, 2f), Random.Range(1f, 3f), Random.Range(-2f, 2f));
#endif
                lrb.angularVelocity = new Vector3(Random.Range(-10f, 10f), Random.Range(-6f, 6f), Random.Range(-10f, 10f));
                Destroy(limb.gameObject, 3.0f);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            var veh = collision.collider.GetComponentInParent<HomeTownStory.Vehicles.VehicleBase>();
            if (veh != null && veh.CurrentSpeedKmh > 14f)
            {
                Vector3 dir = (transform.position - veh.transform.position).normalized + Vector3.up * 0.65f;
                TakeHit(veh.CurrentSpeedKmh * 1.1f, dir * Mathf.Clamp(veh.CurrentSpeedKmh * 0.28f, 6f, 16f));
            }
        }

        private void Update()
        {
            if (_voiceCooldown > 0f) _voiceCooldown -= Time.deltaTime;
            if (_isDead) return;

            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                if (_stunTimer <= 0f)
                {
                    float yaw = transform.eulerAngles.y;
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    transform.position = new Vector3(transform.position.x, Mathf.Max(0.1f, transform.position.y), transform.position.z);
                    _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                    _rb.angularVelocity = Vector3.zero;
                }
                return;
            }

            // Voiced Street Vendors stand behind their stalls, wave & call hilarious Hindi lines!
            if (!string.IsNullOrEmpty(vendorKind) && !isPolice && !isZombie && !isBoss)
            {
                if (playerRef != null)
                {
                    Vector3 toP = playerRef.transform.position - transform.position; toP.y = 0f;
                    float dp = toP.magnitude;
                    if (dp < 16f && dp > 0.2f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP / dp), Time.deltaTime * 5f);
                        if (_voiceCooldown <= 0f && Random.value < 0.018f)
                        {
                            string[] pool = vendorKind == "panipuri" ? PanipuriLines
                                          : vendorKind == "sabzi"    ? SabziLines
                                          : vendorKind == "fal"      ? FalLines
                                          :                            SamosaLines;
                            SayHindi(pool[Random.Range(0, pool.Length)], 6.5f);
                        }
                    }
                }
                AnimateVendorWave();
                return;
            }

            // Friendly nearby spoken Hindi greeting
            if (playerRef != null && _voiceCooldown <= 0f && !isPolice && !isZombie && !isBoss)
            {
                float dp = Vector3.Distance(transform.position, playerRef.transform.position);
                if (dp < 7.5f && Random.value < 0.012f)
                {
                    var greetLines = isFemale ? FriendlyHindiFemale : FriendlyHindiMale;
                    SayHindi(greetLines[Random.Range(0, greetLines.Length)], 6.5f);
                }
            }

            bool chasing = (isZombie || isBoss || (isPolice && HomeTownStory.Systems.WantedSystem.Instance != null && HomeTownStory.Systems.WantedSystem.Instance.Stars > 0)) && playerRef != null;
            if (chasing)
            {
                Vector3 toP = playerRef.transform.position - transform.position; toP.y = 0f;
                float dp = toP.magnitude;
                Vector3 dirP = dp > 0.01f ? toP / dp : transform.forward;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirP), Time.deltaTime * 8f);

                // 2★+ Gun Police stop at mid-range and fire visible shots!
                if (isPolice && policeTier >= 2 && dp <= 19f && dp > 4.2f)
                {
                    _attackCooldown -= Time.deltaTime;
                    if (visual?.RightArmPivot != null) visual.RightArmPivot.localRotation = Quaternion.Euler(-85f, 0f, 0f);
                    if (_attackCooldown <= 0f)
                    {
                        _attackCooldown = 1.15f;
                        AudioManager.Instance?.PlayPistol();
                        visual?.TriggerMuzzleFlash();
                        Vector3 mz = visual?.MuzzlePoint != null ? visual.MuzzlePoint.position : (transform.position + Vector3.up * 1.25f + transform.forward * 0.8f);
                        HomeTownStory.Systems.WeaponSystem.SpawnTracer(mz, playerRef.transform.position + Vector3.up * 1.1f, Palette.SunWarm);
                        // Moderate hit chance so player can dodge/run behind buildings!
                        if (Random.value < 0.55f) playerRef.ApplyDamage(8f);
                    }
                    if (dp > 11f) MoveToward(dirP, 4.6f);
                    else AnimateIdle();
                    return;
                }

                float stopDist = isPolice ? 2.1f : 2.2f;
                if (dp > stopDist)
                {
                    MoveToward(dirP, isBoss ? 4.8f : (isPolice ? (policeTier == 1 ? 6.2f : 5.6f) : 3.2f));
                    AnimateWalk();
                }
                else
                {
                    _attackCooldown -= Time.deltaTime;
                    if (_attackCooldown <= 0f)
                    {
                        _attackCooldown = isBoss ? 1.0f : (isPolice ? 0.95f : 1.3f);
                        _swingAnimTimer = 0.34f;
                        if (isZombie) SayHindi(ZombieHindi[Random.Range(0, ZombieHindi.Length)], 4f);
                        if (isPolice)
                        {
                            AudioManager.Instance?.PlayPunch();
                            SayHindi(PoliceHindi[Random.Range(0, PoliceHindi.Length)], 4.5f);
                        }
                        playerRef.ApplyDamage(isBoss ? 14f : (isPolice ? (policeTier == 1 ? 7f : 10f) : 7f));
                    }
                    if (_swingAnimTimer > 0f)
                    {
                        _swingAnimTimer -= Time.deltaTime;
                        float p = Mathf.Sin((1f - Mathf.Clamp01(_swingAnimTimer / 0.34f)) * Mathf.PI);
                        if (visual?.RightArmPivot != null) visual.RightArmPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-125f, -32f, p), 0f, -14f * p);
                        if (visual?.TorsoPivot != null) visual.TorsoPivot.localRotation = Quaternion.Euler(14f * p, -20f * p, 0f);
                    }
                    else AnimateIdle();
                }
                return;
            }

            if (pauseTimer > 0f) { pauseTimer -= Time.deltaTime; AnimateIdle(); return; }
            Vector3 to = targetPoint - transform.position; to.y = 0f;
            if (to.magnitude < 2.8f)
            {
                pauseTimer = Random.Range(1.2f, 3.8f);
                if (waypoints != null && waypoints.Count > 0)
                {
                    _wpIndex = (_wpIndex + Random.Range(1, waypoints.Count)) % waypoints.Count;
                    targetPoint = waypoints[_wpIndex] + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                }
                return;
            }
            MoveToward(to.normalized, walkSpeed);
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
            float spdMul = Mathf.Clamp(walkSpeed / 2.6f, 0.75f, 1.55f);
            _phase += Time.deltaTime * 7.2f * spdMul;
            float sin = Mathf.Sin(_phase);
            float legAng = sin * 34f;
            float dt = Time.deltaTime * 11f;

            if (visual.TorsoPivot != null)
            {
                visual.TorsoPivot.localPosition = Vector3.Lerp(visual.TorsoPivot.localPosition, new Vector3(0f, 0.76f + Mathf.Abs(sin) * 0.045f, 0f), dt);
                visual.TorsoPivot.localRotation = Quaternion.Slerp(visual.TorsoPivot.localRotation, Quaternion.Euler(7f * spdMul, -sin * 9f, sin * 3.2f), dt);
            }
            if (visual.HeadPivot != null)
                visual.HeadPivot.localRotation = Quaternion.Slerp(visual.HeadPivot.localRotation, Quaternion.Euler(-4f, sin * 6f, -sin * 2f), dt);
            if (visual.LeftLegPivot != null)
                visual.LeftLegPivot.localRotation = Quaternion.Slerp(visual.LeftLegPivot.localRotation, Quaternion.Euler(legAng, 0f, 0f), dt);
            if (visual.RightLegPivot != null)
                visual.RightLegPivot.localRotation = Quaternion.Slerp(visual.RightLegPivot.localRotation, Quaternion.Euler(-legAng, 0f, 0f), dt);
            if (visual.LeftArmPivot != null)
                visual.LeftArmPivot.localRotation = Quaternion.Slerp(visual.LeftArmPivot.localRotation, Quaternion.Euler(-legAng * 0.78f, 0f, 5f), dt);
            if (visual.RightArmPivot != null)
            {
                Quaternion targetR = isPolice ? Quaternion.Euler(-76f, 0f, -4f) : Quaternion.Euler(legAng * 0.78f, 0f, -5f);
                visual.RightArmPivot.localRotation = Quaternion.Slerp(visual.RightArmPivot.localRotation, targetR, dt);
            }
        }

        private void AnimateVendorWave()
        {
            if (visual == null) return;
            float t = Time.time * 4.2f + _phase;
            float dt = Time.deltaTime * 8f;
            if (visual.TorsoPivot != null)
            {
                visual.TorsoPivot.localPosition = Vector3.Lerp(visual.TorsoPivot.localPosition, new Vector3(0f, 0.76f + Mathf.Sin(t * 0.5f) * 0.015f, 0f), dt);
                visual.TorsoPivot.localRotation = Quaternion.Slerp(visual.TorsoPivot.localRotation, Quaternion.Euler(0f, Mathf.Sin(t * 0.35f) * 8f, 0f), dt);
            }
            if (visual.RightArmPivot != null)
                visual.RightArmPivot.localRotation = Quaternion.Slerp(visual.RightArmPivot.localRotation, Quaternion.Euler(-135f + Mathf.Sin(t) * 24f, 0f, -18f), dt);
            if (visual.LeftArmPivot != null)
                visual.LeftArmPivot.localRotation = Quaternion.Slerp(visual.LeftArmPivot.localRotation, Quaternion.Euler(-22f, 0f, 10f), dt);
            if (visual.LeftLegPivot != null) visual.LeftLegPivot.localRotation = Quaternion.Slerp(visual.LeftLegPivot.localRotation, Quaternion.identity, dt);
            if (visual.RightLegPivot != null) visual.RightLegPivot.localRotation = Quaternion.Slerp(visual.RightLegPivot.localRotation, Quaternion.identity, dt);
            if (visual.HeadPivot != null) visual.HeadPivot.localRotation = Quaternion.Slerp(visual.HeadPivot.localRotation, Quaternion.Euler(Mathf.Sin(t * 0.5f) * 6f, Mathf.Sin(t * 0.4f) * 14f, 0f), dt);
        }

        private void AnimateIdle()
        {
            if (visual == null) return;
            float dt = Time.deltaTime * 9f;
            float breathe = Mathf.Sin(Time.time * 2.1f + _phase) * 0.016f;
            if (visual.TorsoPivot != null)
            {
                visual.TorsoPivot.localPosition = Vector3.Lerp(visual.TorsoPivot.localPosition, new Vector3(0f, 0.76f + breathe, 0f), dt);
                visual.TorsoPivot.localRotation = Quaternion.Slerp(visual.TorsoPivot.localRotation, Quaternion.identity, dt);
            }
            if (visual.LeftLegPivot != null) visual.LeftLegPivot.localRotation = Quaternion.Slerp(visual.LeftLegPivot.localRotation, Quaternion.identity, dt);
            if (visual.RightLegPivot != null) visual.RightLegPivot.localRotation = Quaternion.Slerp(visual.RightLegPivot.localRotation, Quaternion.identity, dt);
            if (visual.LeftArmPivot != null) visual.LeftArmPivot.localRotation = Quaternion.Slerp(visual.LeftArmPivot.localRotation, Quaternion.Euler(0f, 0f, 4f), dt);
            if (visual.RightArmPivot != null && !isPolice) visual.RightArmPivot.localRotation = Quaternion.Slerp(visual.RightArmPivot.localRotation, Quaternion.Euler(0f, 0f, -4f), dt);
            if (visual.HeadPivot != null)
                visual.HeadPivot.localRotation = Quaternion.Slerp(visual.HeadPivot.localRotation, Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.1f + _phase) * 16f, 0f), dt * 0.6f);
        }

        public void SetPoliceTier(int tier)
        {
            policeTier = tier;
            if (isPolice && visual != null)
                visual.EquipWeaponVisual(tier >= 2 ? 1 : 6); // 6 = wooden lathi/stick, 1 = Pistol!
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

        public static NPCWalker SpawnOne(Transform parent, Vector3 pos, List<Vector3> waypoints, PlayerController player, bool isPolice, bool isZombie, bool isBoss, int seed, int polTier = 1)
        {
            bool female = !isPolice && !isBoss && !isZombie && (seed % 2 == 1);
            var go = new GameObject(isBoss ? "BossVillain" : isZombie ? $"Zombie_{seed}" : isPolice ? $"Police_{seed}" : (female ? $"NPC_F_{seed}" : $"NPC_M_{seed}"));
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var vis = go.AddComponent<VoxelCharacterBuilder>();
            int[] femaleShirts = { 1, 2, 4, 5, 7 }; // Warm magenta, red, marigold, teal, pink/saffron kurti/sari tones
            int[] femalePants = { 0, 1, 3, 5, 6 };
            var data = new CharacterCustomizationData
            {
                skinColorIndex = isZombie ? 3 : Random.Range(0, Palette.SkinTones.Length),
                hairStyleIndex = female ? 3 : Random.Range(0, 3),
                hairColorIndex = Random.Range(0, 4),
                shirtColorIndex = isBoss ? 2 : isZombie ? 3 : (female ? femaleShirts[Random.Range(0, femaleShirts.Length)] : Random.Range(0, Palette.ClothingColors.Length)),
                pantsColorIndex = isBoss ? 8 : (female ? femalePants[Random.Range(0, femalePants.Length)] : Random.Range(0, Palette.ClothingColors.Length)),
                shoeColorIndex = Random.Range(0, Palette.ShoeColors.Length),
                accessoryIndex = isBoss ? 3 : (female ? 0 : (Random.value < 0.35f ? 2 : (Random.value < 0.5f ? 1 : 0))),
                bodyScale = isBoss ? 1.45f : (female ? Random.Range(0.90f, 0.98f) : Random.Range(0.96f, 1.07f))
            };
            vis.Build(data, isPolice, female);
            if (isPolice) vis.EquipWeaponVisual(polTier >= 2 ? 1 : 6); // 1★ cops hold stick, 2★+ hold Pistol!

            var walker = go.AddComponent<NPCWalker>();
            walker.visual = vis;
            walker.waypoints = waypoints;
            walker.playerRef = player;
            walker.isPolice = isPolice;
            walker.policeTier = polTier;
            walker.isFemale = female;
            walker.isZombie = isZombie;
            walker.isBoss = isBoss;
            walker.health = isBoss ? 400f : isPolice ? 95f : isZombie ? 50f : 120f;
            walker.walkSpeed = Random.Range(2.0f, 3.1f);
            return walker;
        }
    }
}
