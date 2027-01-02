using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.Building
{
    public enum BuildPieceType
    {
        Block = 0,
        Wall = 1,
        Door = 2,
        Furniture = 3
    }

    [Serializable]
    public struct PlacedPieceRecord
    {
        public int type;
        public Vector3 position;
        public float yaw;
    }

    [Serializable]
    public class PlotSavePayload
    {
        public List<PlacedPieceRecord> pieces = new List<PlacedPieceRecord>();
    }

    /// <summary>
    /// Section 12 Grid Building Mode on owned plots:
    /// place, rotate (90 deg), delete blocks/walls/doors/furniture with object limit & JSON save.
    /// </summary>
    public class PlotBuilderSystem : MonoBehaviour
    {
        public static PlotBuilderSystem Instance { get; private set; }

        [SerializeField] private Transform playerTransform;
        [SerializeField] private float gridSizeMeters = 2.0f;
        [SerializeField] private int maxPlacedObjects = 40;
        [SerializeField] private Material buildMaterial;

        public BuildPieceType SelectedType { get; private set; } = BuildPieceType.Block;
        public float CurrentYaw { get; private set; }
        public int PlacedCount => _placed.Count;

        private readonly List<(PlacedPieceRecord rec, GameObject go)> _placed = new List<(PlacedPieceRecord, GameObject)>(40);
        private string SavePath => Path.Combine(Application.persistentDataPath, "hts_plot_layout.json");

        public void Configure(Transform player, Material mat)
        {
            playerTransform = player;
            buildMaterial = mat;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void CyclePieceType()
        {
            SelectedType = (BuildPieceType)(((int)SelectedType + 1) % 4);
            AudioManager.Instance?.PlayInteractionDialogue("Builder", $"Selected: {SelectedType} ({PlacedCount}/{maxPlacedObjects})", null);
        }

        public void RotatePiece90()
        {
            CurrentYaw = (CurrentYaw + 90f) % 360f;
        }

        public void PlaceInFrontOfPlayer()
        {
            if (playerTransform == null) return;
            if (_placed.Count >= maxPlacedObjects)
            {
                AudioManager.Instance?.PlayInteractionDialogue("Builder", $"Plot limit reached ({maxPlacedObjects}/{maxPlacedObjects}).", null);
                return;
            }

            Vector3 raw = playerTransform.position + playerTransform.forward * 3.5f;
            Vector3 snapped = new Vector3(
                Mathf.Round(raw.x / gridSizeMeters) * gridSizeMeters,
                raw.y,
                Mathf.Round(raw.z / gridSizeMeters) * gridSizeMeters);

            var rec = new PlacedPieceRecord { type = (int)SelectedType, position = snapped, yaw = CurrentYaw };
            SpawnPiece(rec);
            SaveLayout();
        }

        public void DeleteLastPiece()
        {
            if (_placed.Count == 0) return;
            int last = _placed.Count - 1;
            if (_placed[last].go != null) Destroy(_placed[last].go);
            _placed.RemoveAt(last);
            SaveLayout();
        }

        private void SpawnPiece(PlacedPieceRecord rec)
        {
            var pieceType = (BuildPieceType)rec.type;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"PlotPiece_{pieceType}";
            go.transform.SetParent(transform, false);
            Vector3 size = pieceType == BuildPieceType.Wall ? new Vector3(2.0f, 2.8f, 0.35f)
                : pieceType == BuildPieceType.Door ? new Vector3(1.2f, 2.2f, 0.22f)
                : pieceType == BuildPieceType.Furniture ? new Vector3(1.4f, 0.75f, 0.9f)
                : new Vector3(1.8f, 1.0f, 1.8f);
            go.transform.localScale = size;
            go.transform.position = rec.position + Vector3.up * (size.y * 0.5f);
            go.transform.rotation = Quaternion.Euler(0f, rec.yaw, 0f);
            if (buildMaterial != null) go.GetComponent<Renderer>().sharedMaterial = buildMaterial;
            _placed.Add((rec, go));
        }

        public void SaveLayout()
        {
            try
            {
                var payload = new PlotSavePayload();
                for (int i = 0; i < _placed.Count; i++) payload.pieces.Add(_placed[i].rec);
                File.WriteAllText(SavePath, JsonUtility.ToJson(payload, true));
            }
            catch (Exception ex) { Debug.LogWarning("[PlotBuilder] Save error: " + ex.Message); }
        }

        public void LoadLayout()
        {
            if (!File.Exists(SavePath)) return;
            try
            {
                for (int i = 0; i < _placed.Count; i++) if (_placed[i].go != null) Destroy(_placed[i].go);
                _placed.Clear();
                var payload = JsonUtility.FromJson<PlotSavePayload>(File.ReadAllText(SavePath));
                if (payload?.pieces == null) return;
                for (int i = 0; i < payload.pieces.Count && i < maxPlacedObjects; i++)
                    SpawnPiece(payload.pieces[i]);
            }
            catch (Exception ex) { Debug.LogWarning("[PlotBuilder] Load error: " + ex.Message); }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
