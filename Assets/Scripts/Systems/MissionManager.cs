using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using HomeTownStory.World;
using UnityEngine;

namespace HomeTownStory.Systems
{
    public enum MissionKind { None, RunawayGoat, ChaiDelivery, WeddingDJ, MonkeyChase, VillainBoss, TaxiJob, MiniGame }

    /// <summary>
    /// Phase 4 Story, Funny Local Missions, Jobs, Boss Fight & Mini-Games (no gambling).
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }
        public MissionKind ActiveMission { get; private set; } = MissionKind.None;
        public string ActiveTitle { get; private set; } = "";
        public float MissionTimer { get; private set; }
        public Vector3 ObjectivePos { get; private set; }

        private PlayerController _player;
        private GameObject _beacon;
        private AnimalAgent _activeGoat;
        private NPCWalker _activeBoss;
        private int _zombiesDefeated;

        public void Initialize(PlayerController player)
        {
            Instance = this;
            _player = player;
        }

        public void StartMission(MissionKind kind)
        {
            ClearMission();
            ActiveMission = kind;
            AudioManager.Instance?.PlayIntroChime();
            Vector3 pPos = _player != null ? _player.transform.position : Vector3.zero;

            switch (kind)
            {
                case MissionKind.RunawayGoat:
                    ActiveTitle = "CATCH THE RUNAWAY GOAT!";
                    MissionTimer = 60f;
                    _activeGoat = AnimalSpawner.SpawnOne(transform, AnimalKind.Goat, pPos + new Vector3(14f, 0.2f, 10f), _player, 99);
                    _activeGoat.isMissionGoat = true;
                    break;

                case MissionKind.ChaiDelivery:
                    ActiveTitle = "DELIVER HOT CHAI TO BAZAAR!";
                    MissionTimer = 45f;
                    ObjectivePos = new Vector3(26f, 0.5f, 18f);
                    SpawnBeacon(ObjectivePos);
                    break;

                case MissionKind.WeddingDJ:
                    ActiveTitle = "RESCUE WEDDING DJ SPEAKERS!";
                    MissionTimer = 75f;
                    ObjectivePos = new Vector3(-118f, 0.5f, -32f); // Public Park
                    SpawnBeacon(ObjectivePos);
                    break;

                case MissionKind.MonkeyChase:
                    ActiveTitle = "CHASE THE PHONE-STEALING MONKEY!";
                    MissionTimer = 50f;
                    ObjectivePos = new Vector3(134f, 0.5f, 42f); // Stadium
                    SpawnBeacon(ObjectivePos);
                    break;

                case MissionKind.TaxiJob:
                    ActiveTitle = "TAXI: DROP PASSENGER AT BUS STAND!";
                    MissionTimer = 55f;
                    ObjectivePos = new Vector3(32f, 0.5f, -20f);
                    SpawnBeacon(ObjectivePos);
                    break;

                case MissionKind.VillainBoss:
                    ActiveTitle = "BOSS FIGHT: DEFEAT DON BLOCKY!";
                    MissionTimer = 120f;
                    _activeBoss = NPCSpawner.SpawnOne(transform, pPos + new Vector3(0f, 0.3f, 22f), new List<Vector3> { pPos }, _player, false, false, true, 777);
                    _activeBoss.SayHindi("Kushalgarh mera hai! Aa ja lad le!", 4f);
                    break;
            }
        }

        public void PlayMiniGameReward(string name, int reward)
        {
            int mult = (PowerUpSystem.Instance != null && PowerUpSystem.Instance.DoubleMoneyActive) ? 2 : 1;
            SaveManager.Data.money += reward * mult;
            SaveManager.Save();
            ActiveTitle = $"{name}: +₹{reward * mult}!";
            MissionTimer = 3.5f;
            ActiveMission = MissionKind.MiniGame;
            AudioManager.Instance?.PlayIntroChime();
        }

        public void NotifyGoatCaught() => CompleteMission(450, "GOAT CAUGHT!");
        public void NotifyBossDefeated() => CompleteMission(2500, "BOSS DEFEATED!");
        public void NotifyZombieDefeated() { _zombiesDefeated++; }

        private void CompleteMission(int reward, string label)
        {
            int mult = (PowerUpSystem.Instance != null && PowerUpSystem.Instance.DoubleMoneyActive) ? 2 : 1;
            SaveManager.Data.money += reward * mult;
            SaveManager.Save();
            ActiveTitle = $"{label} +₹{reward * mult}";
            ActiveMission = MissionKind.MiniGame;
            MissionTimer = 3.5f;
            if (_beacon != null) Destroy(_beacon);
            AudioManager.Instance?.PlayIntroChime();
        }

        private void ClearMission()
        {
            if (_beacon != null) Destroy(_beacon);
            if (_activeGoat != null) Destroy(_activeGoat.gameObject);
            if (_activeBoss != null) Destroy(_activeBoss.gameObject);
            ActiveMission = MissionKind.None;
            ActiveTitle = "";
            MissionTimer = 0f;
        }

        private void SpawnBeacon(Vector3 pos)
        {
            _beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _beacon.transform.SetParent(transform, false);
            _beacon.transform.position = new Vector3(pos.x, 4f, pos.z);
            _beacon.transform.localScale = new Vector3(2.8f, 8f, 2.8f);
            _beacon.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.AccentMarigold, 0.5f, 0f, true);
            Destroy(_beacon.GetComponent<Collider>());
        }

        private void Update()
        {
            if (ActiveMission == MissionKind.None) return;
            MissionTimer -= Time.deltaTime;

            if (ActiveMission == MissionKind.MiniGame)
            {
                if (MissionTimer <= 0f) { ActiveMission = MissionKind.None; ActiveTitle = ""; }
                return;
            }

            if (ActiveMission == MissionKind.ChaiDelivery || ActiveMission == MissionKind.WeddingDJ
                || ActiveMission == MissionKind.MonkeyChase || ActiveMission == MissionKind.TaxiJob)
            {
                if (_player != null && Vector3.Distance(_player.transform.position, ObjectivePos) < 7.5f)
                {
                    int pay = ActiveMission == MissionKind.WeddingDJ ? 650 : 350;
                    CompleteMission(pay, "MISSION DONE!");
                    return;
                }
            }

            if (MissionTimer <= 0f)
            {
                ActiveTitle = "MISSION TIME UP!";
                ClearMission();
            }
        }
    }
}
