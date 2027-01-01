using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    /// <summary>
    /// Simple lively townsfolk NPCs walking along sidewalks between public places
    /// (Market, Bus Stand, Park, Temple, Stadium, Hospital, School).
    /// </summary>
    public class NPCWalker : MonoBehaviour
    {
        public Vector3 targetPoint;
        public float walkSpeed = 2.4f;
        public float pauseTimer = 0f;
        public VoxelCharacterBuilder visual;
        public List<Vector3> waypoints;

        private float _phase;
        private int _wpIndex;

        private void Start()
        {
            _phase = Random.Range(0f, 6.28f);
            if (waypoints != null && waypoints.Count > 0)
            {
                _wpIndex = Random.Range(0, waypoints.Count);
                targetPoint = waypoints[_wpIndex];
            }
        }

        private void Update()
        {
            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                AnimateIdle();
                return;
            }

            Vector3 to = targetPoint - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist < 2.2f)
            {
                pauseTimer = Random.Range(1.2f, 4.0f);
                if (waypoints != null && waypoints.Count > 0)
                {
                    _wpIndex = (_wpIndex + Random.Range(1, waypoints.Count)) % waypoints.Count;
                    targetPoint = waypoints[_wpIndex] + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
                }
                return;
            }

            Vector3 dir = to / dist;
            transform.position += dir * (walkSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
            AnimateWalk();
        }

        private void AnimateWalk()
        {
            if (visual == null) return;
            _phase += Time.deltaTime * 7.5f;
            float s = Mathf.Sin(_phase) * 28f;
            if (visual.LeftLegPivot != null) visual.LeftLegPivot.localRotation = Quaternion.Euler(s, 0f, 0f);
            if (visual.RightLegPivot != null) visual.RightLegPivot.localRotation = Quaternion.Euler(-s, 0f, 0f);
            if (visual.LeftArmPivot != null) visual.LeftArmPivot.localRotation = Quaternion.Euler(-s * 0.7f, 0f, 4f);
            if (visual.RightArmPivot != null) visual.RightArmPivot.localRotation = Quaternion.Euler(s * 0.7f, 0f, -4f);
            if (visual.TorsoPivot != null) visual.TorsoPivot.localPosition = new Vector3(0f, 0.72f + Mathf.Abs(Mathf.Sin(_phase)) * 0.04f, 0f);
        }

        private void AnimateIdle()
        {
            if (visual == null) return;
            _phase += Time.deltaTime * 2f;
            if (visual.LeftLegPivot != null) visual.LeftLegPivot.localRotation = Quaternion.Lerp(visual.LeftLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            if (visual.RightLegPivot != null) visual.RightLegPivot.localRotation = Quaternion.Lerp(visual.RightLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            if (visual.TorsoPivot != null) visual.TorsoPivot.localPosition = new Vector3(0f, 0.72f + Mathf.Sin(_phase) * 0.015f, 0f);
        }
    }

    public static class NPCSpawner
    {
        public static Transform SpawnTownNPCs(Transform parent, List<Vector3> publicSpots, int count = 26)
        {
            var root = new GameObject("TownNPCs").transform;
            root.SetParent(parent, false);
            if (publicSpots == null || publicSpots.Count == 0) return root;

            for (int i = 0; i < count; i++)
            {
                Vector3 spawn = publicSpots[i % publicSpots.Count] + new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(-7f, 7f));
                var go = new GameObject($"NPC_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = spawn;

                var vis = go.AddComponent<VoxelCharacterBuilder>();
                var data = new CharacterCustomizationData
                {
                    skinColorIndex = Random.Range(0, Palette.SkinTones.Length),
                    hairStyleIndex = Random.Range(0, 5),
                    hairColorIndex = Random.Range(0, 4),
                    shirtColorIndex = Random.Range(0, Palette.ClothingColors.Length),
                    pantsColorIndex = Random.Range(0, Palette.ClothingColors.Length),
                    shoeColorIndex = Random.Range(0, Palette.ShoeColors.Length),
                    accessoryIndex = Random.value < 0.35f ? 2 : (Random.value < 0.5f ? 1 : (Random.value < 0.3f ? 4 : 0)),
                    bodyScale = Random.Range(0.92f, 1.06f)
                };
                vis.Build(data);

                var walker = go.AddComponent<NPCWalker>();
                walker.visual = vis;
                walker.waypoints = publicSpots;
                walker.walkSpeed = Random.Range(1.9f, 3.0f);
            }
            return root;
        }
    }
}
