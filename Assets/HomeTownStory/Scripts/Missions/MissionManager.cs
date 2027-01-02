using System.Collections.Generic;
using UnityEngine;
using HomeTownStory.Core;
using HomeTownStory.Police;
using HomeTownStory.World;

namespace HomeTownStory.Missions
{
    /// <summary>
    /// Runs story missions sequentially (Missions 1–4 in Phase 7), updates GPS waypoint,
    /// renders a glowing objective beacon pillar, handles fail/retry/skip-after-3-fails,
    /// plays intro/outro cutscenes, grants rewards, and triggers atomic autosave.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [SerializeField] private List<MissionDefinition> missions = new List<MissionDefinition>();
        [SerializeField] private Transform playerTransform;

        public int CurrentMissionIndex { get; private set; }
        public int CurrentStepIndex { get; private set; }
        public int FailCount { get; private set; }
        public int Respect { get; private set; }
        public bool IsMissionActive { get; private set; }
        public IReadOnlyList<string> CompletedMissionIds => _completedIds;
        public MissionDefinition ActiveMission => (IsMissionActive && CurrentMissionIndex >= 0 && CurrentMissionIndex < missions.Count) ? missions[CurrentMissionIndex] : null;

        private readonly List<string> _completedIds = new List<string>(16);
        private GameObject _beaconPillar;
        private float _timeRemaining;
        private float _hudTimer;
        private bool _waitingForCutscene;

        public void Configure(List<MissionDefinition> list, Transform player)
        {
            missions = list;
            playerTransform = player;
        }

        public void AppendMissions(List<MissionDefinition> extra)
        {
            if (extra == null) return;
            if (missions == null) missions = new List<MissionDefinition>();
            for (int i = 0; i < extra.Count; i++)
            {
                var m = extra[i];
                if (m != null && !missions.Contains(m)) missions.Add(m);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CreateBeaconPillar();
        }

        private void Start()
        {
            if (missions != null && missions.Count > 0)
                StartMission(0, true);
        }

        private void CreateBeaconPillar()
        {
            _beaconPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _beaconPillar.name = "MissionBeaconFX";
            Destroy(_beaconPillar.GetComponent<Collider>());
            _beaconPillar.transform.localScale = new Vector3(2.8f, 18f, 2.8f);
            var mr = _beaconPillar.GetComponent<Renderer>();
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            var m = new Material(sh) { color = new Color(0.98f, 0.78f, 0.22f, 0.55f) };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.98f, 0.78f, 0.22f, 0.55f));
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beaconPillar.SetActive(false);
        }

        public void StartMission(int index, bool playIntro = true)
        {
            if (missions == null || index < 0 || index >= missions.Count)
            {
                IsMissionActive = false;
                if (_beaconPillar != null) _beaconPillar.SetActive(false);
                EventBus.Publish(new MissionUpdatedEvent(false, "", "All Missions Complete", "", 0f, 0f, false));
                return;
            }

            CurrentMissionIndex = index;
            CurrentStepIndex = 0;
            FailCount = 0;
            IsMissionActive = true;
            var m = missions[index];
            _timeRemaining = m.timeLimitSeconds;

            if (playIntro && CutscenePlayer.Instance != null && m.introShots != null && m.introShots.Count > 0)
            {
                _waitingForCutscene = true;
                if (_beaconPillar != null) _beaconPillar.SetActive(false);
                CutscenePlayer.Instance.PlayShots(m.introShots, () =>
                {
                    _waitingForCutscene = false;
                    ActivateCurrentStep();
                });
            }
            else
            {
                ActivateCurrentStep();
            }
        }

        private void ActivateCurrentStep()
        {
            var m = ActiveMission;
            if (m == null || CurrentStepIndex >= m.objectives.Count)
            {
                CompleteActiveMission();
                return;
            }

            var step = m.objectives[CurrentStepIndex];
            if (step.forceWeatherOnStart && WeatherManager.Instance != null)
                WeatherManager.Instance.SetWeather(step.forcedWeather);
            if (step.triggerWantedStars > 0 && WantedManager.Instance != null)
                WantedManager.Instance.SetStars(step.triggerWantedStars);

            if (_beaconPillar != null)
            {
                _beaconPillar.transform.position = step.worldPosition + Vector3.up * 18f;
                _beaconPillar.SetActive(true);
            }

            WorldChunkStreamer.Instance?.SetWaypoint(new Vector2(step.worldPosition.x, step.worldPosition.z), m.title);
            PublishUpdate(0f);
        }

        private void Update()
        {
            if (!IsMissionActive || _waitingForCutscene || playerTransform == null) return;
            if (QualityAndPerformanceManager.Instance != null && QualityAndPerformanceManager.Instance.IsPaused)
                return;

            var m = ActiveMission;
            if (m == null || CurrentStepIndex >= m.objectives.Count) return;

            float dt = Time.deltaTime;
            if (m.timeLimitSeconds > 0f)
            {
                _timeRemaining -= dt;
                if (_timeRemaining <= 0f)
                {
                    FailActiveMission("Time ran out! Retrying checkpoint.");
                    return;
                }
            }

            var step = m.objectives[CurrentStepIndex];
            Vector3 actorPos = playerTransform.parent != null ? playerTransform.root.position : playerTransform.position;
            float dist = Vector2.Distance(new Vector2(actorPos.x, actorPos.z), new Vector2(step.worldPosition.x, step.worldPosition.z));

            if (dist <= step.triggerRadiusMeters)
            {
                CurrentStepIndex++;
                if (CurrentStepIndex >= m.objectives.Count) CompleteActiveMission();
                else ActivateCurrentStep();
                return;
            }

            _hudTimer += dt;
            if (_hudTimer >= 0.2f)
            {
                _hudTimer = 0f;
                PublishUpdate(dist);
            }
        }

        public void FailActiveMission(string reason)
        {
            var m = ActiveMission;
            if (m == null) return;
            FailCount++;
            _timeRemaining = m.timeLimitSeconds;
            AudioManager.Instance?.PlayInteractionDialogue("Mission", $"{reason} (Fail {FailCount}/{m.failLimitBeforeSkip})", null);
            PublishUpdate(0f);
        }

        public void SkipActiveMission()
        {
            var m = ActiveMission;
            if (m == null) return;
            AudioManager.Instance?.PlayInteractionDialogue("Mission", $"Skipped '{m.title}'. Moving ahead!", null);
            MarkCompleted(m.missionId);
            SaveSystem.Instance?.Autosave();
            StartMission(CurrentMissionIndex + 1, true);
        }

        private void CompleteActiveMission()
        {
            var m = ActiveMission;
            if (m == null) return;
            if (_beaconPillar != null) _beaconPillar.SetActive(false);

            MarkCompleted(m.missionId);
            PlayerWallet.Instance?.AddMoney(m.rewardMoney);
            Respect += m.rewardRespect;
            EventBus.Publish(new MissionCompletedEvent(m.missionId, m.title, m.rewardMoney, m.rewardRespect));
            SaveSystem.Instance?.Autosave();

            int nextIdx = CurrentMissionIndex + 1;
            if (CutscenePlayer.Instance != null && m.outroShots != null && m.outroShots.Count > 0)
            {
                _waitingForCutscene = true;
                CutscenePlayer.Instance.PlayShots(m.outroShots, () =>
                {
                    _waitingForCutscene = false;
                    StartMission(nextIdx, true);
                });
            }
            else
            {
                StartMission(nextIdx, true);
            }
        }

        public void RestoreProgress(int missionIndex, List<string> completed, int respect)
        {
            _completedIds.Clear();
            if (completed != null) _completedIds.AddRange(completed);
            Respect = respect;
            StartMission(Mathf.Clamp(missionIndex, 0, Mathf.Max(0, missions.Count)), false);
        }

        private void MarkCompleted(string id)
        {
            if (!string.IsNullOrEmpty(id) && !_completedIds.Contains(id))
                _completedIds.Add(id);
        }

        private void PublishUpdate(float dist)
        {
            var m = ActiveMission;
            if (m == null || CurrentStepIndex >= m.objectives.Count) return;
            bool canSkip = FailCount >= m.failLimitBeforeSkip;
            EventBus.Publish(new MissionUpdatedEvent(
                true, m.missionId, m.title, m.objectives[CurrentStepIndex].instruction,
                dist, m.timeLimitSeconds > 0f ? _timeRemaining : 0f, canSkip));
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
