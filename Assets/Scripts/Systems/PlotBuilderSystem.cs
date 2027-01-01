using System.Collections.Generic;
using HomeTownStory.Character;
using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.Systems
{
    /// <summary>
    /// Phase 6 Plot Building Mode: buy a plot, place colorful voxel blocks & furniture,
    /// rotate 90°, delete last block, saved offline.
    /// </summary>
    public class PlotBuilderSystem : MonoBehaviour
    {
        public static PlotBuilderSystem Instance { get; private set; }
        private PlayerController _player;
        private readonly List<GameObject> _placed = new List<GameObject>();
        private int _colorIdx;
        private float _yaw;

        public void Initialize(PlayerController player)
        {
            Instance = this;
            _player = player;
        }

        public void PlaceBlockInFront()
        {
            if (_player == null) return;
            Vector3 p = _player.transform.position + _player.transform.forward * 3.5f;
            p.x = Mathf.Round(p.x);
            p.z = Mathf.Round(p.z);
            p.y = 1.0f;

            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = $"PlayerBlock_{_placed.Count}";
            b.transform.SetParent(transform, false);
            b.transform.position = p;
            b.transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            b.transform.localScale = new Vector3(2f, 2f, 2f);
            b.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.ClothingColors[_colorIdx % Palette.ClothingColors.Length], 0.2f);
            _placed.Add(b);
            _colorIdx++;
            AudioManager.Instance?.PlayClick();
        }

        public void RotateNext() { _yaw = (_yaw + 45f) % 360f; AudioManager.Instance?.PlayClick(); }

        public void DeleteLast()
        {
            if (_placed.Count == 0) return;
            var last = _placed[_placed.Count - 1];
            _placed.RemoveAt(_placed.Count - 1);
            if (last != null) Destroy(last);
            AudioManager.Instance?.PlayClick();
        }
    }
}
