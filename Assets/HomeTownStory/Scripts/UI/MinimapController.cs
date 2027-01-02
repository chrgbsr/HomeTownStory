using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.World;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Modern rotating mobile minimap (zero extra scene Camera!).
    /// Displays baked TownRegionData roads/water/buildings, fog of exploration,
    /// landmark dots, live GPS route line, pulsing waypoint marker, and player arrow.
    /// Tap the minimap to open FullMapController.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorldChunkStreamer streamer;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private FullMapController fullMap;

        [Header("UI Elements")]
        [SerializeField] private RawImage mapImage;
        [SerializeField] private RawImage fogImage;
        [SerializeField] private RectTransform viewportRect;
        [SerializeField] private RectTransform playerArrow;
        [SerializeField] private RectTransform northBadge;
        [SerializeField] private RectTransform waypointDot;
        [SerializeField] private MapRouteGraphic routeGraphic;
        [SerializeField] private RectTransform iconLayer;
        [SerializeField] private Text footerText;

        public Texture2D SharedBakedTexture { get; private set; }
        public bool RotateWithCamera { get; set; } = true;

        private readonly List<RectTransform> _landmarkDots = new List<RectTransform>(32);
        private readonly List<Vector2> _routeLocalPts = new List<Vector2>(64);
        private string _bakedRegionId = string.Empty;
        private string _regionName = string.Empty;
        private string _wpLabel = string.Empty;
        private float _wpDist;
        private bool _wpActive;
        private float _uiUpdateTimer;

        public void Bind(
            WorldChunkStreamer worldStreamer,
            Transform player,
            Transform cam,
            FullMapController fullMapCtrl,
            RawImage mapImg,
            RawImage fogImg,
            RectTransform viewport,
            RectTransform arrow,
            RectTransform north,
            RectTransform wpDot,
            MapRouteGraphic route,
            RectTransform icons,
            Text footer)
        {
            streamer = worldStreamer;
            playerTransform = player;
            cameraTransform = cam;
            fullMap = fullMapCtrl;
            mapImage = mapImg;
            fogImage = fogImg;
            viewportRect = viewport;
            playerArrow = arrow;
            northBadge = north;
            waypointDot = wpDot;
            routeGraphic = route;
            iconLayer = icons;
            footerText = footer;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RegionChangedEvent>(OnRegionChanged);
            EventBus.Subscribe<WaypointChangedEvent>(OnWaypointChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RegionChangedEvent>(OnRegionChanged);
            EventBus.Unsubscribe<WaypointChangedEvent>(OnWaypointChanged);
        }

        private void Start()
        {
            if (streamer != null && streamer.Config != null)
                RotateWithCamera = streamer.Config.minimapRotatesByDefault;
            EnsureBakedMap();
        }

        private void OnRegionChanged(RegionChangedEvent e)
        {
            _regionName = e.DisplayName;
            _bakedRegionId = string.Empty;
            EnsureBakedMap();
            UpdateFooter();
        }

        private void OnWaypointChanged(WaypointChangedEvent e)
        {
            _wpActive = e.Active;
            _wpLabel = e.Label;
            _wpDist = e.DistanceMeters;
            if (waypointDot != null) waypointDot.gameObject.SetActive(e.Active);
            if (!e.Active && routeGraphic != null) routeGraphic.ClearPoints();
            UpdateFooter();
        }

        private void EnsureBakedMap()
        {
            if (streamer == null || streamer.ActiveRegion == null) return;
            var region = streamer.ActiveRegion;
            if (_bakedRegionId == region.regionId && SharedBakedTexture != null) return;

            if (SharedBakedTexture != null) Destroy(SharedBakedTexture);
            int res = streamer.Config != null ? streamer.Config.mapTextureResolution : 512;
            SharedBakedTexture = MapTextureBaker.BakeRegionTexture(region, res);
            _bakedRegionId = region.regionId;
            _regionName = region.displayName;

            if (mapImage != null) mapImage.texture = SharedBakedTexture;
            if (fogImage != null && streamer.FogOfWar != null) fogImage.texture = streamer.FogOfWar.FogTexture;

            RebuildLandmarkDots(region);
            if (fullMap != null) fullMap.RefreshRegionTexture(SharedBakedTexture, region);
            UpdateFooter();
        }

        private void RebuildLandmarkDots(TownRegionData region)
        {
            if (iconLayer == null) return;
            for (int i = 0; i < _landmarkDots.Count; i++)
                if (_landmarkDots[i] != null) Destroy(_landmarkDots[i].gameObject);
            _landmarkDots.Clear();

            for (int i = 0; i < region.landmarks.Count; i++)
            {
                var lm = region.landmarks[i];
                var dotGo = new GameObject($"LM_{lm.id}", typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(iconLayer, false);
                var rt = dotGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(8f, 8f);
                var img = dotGo.GetComponent<Image>();
                img.color = lm.iconColor;
                img.raycastTarget = false;
                _landmarkDots.Add(rt);
            }
        }

        public void OnMinimapTap()
        {
            if (fullMap != null) fullMap.Open();
        }

        private void LateUpdate()
        {
            if (streamer == null || streamer.ActiveRegion == null || playerTransform == null || viewportRect == null)
                return;

            EnsureBakedMap();
            var region = streamer.ActiveRegion;
            float viewRadius = streamer.Config != null ? streamer.Config.minimapViewRadiusMeters : 145f;
            float halfViewPx = Mathf.Min(viewportRect.rect.width, viewportRect.rect.height) * 0.5f;
            float pxPerMeter = halfViewPx / Mathf.Max(20f, viewRadius);

            Vector2 playerXZ = new Vector2(playerTransform.position.x, playerTransform.position.z);
            float mapYaw = (RotateWithCamera && cameraTransform != null) ? cameraTransform.eulerAngles.y : 0f;
            float cos = Mathf.Cos(mapYaw * Mathf.Deg2Rad);
            float sin = Mathf.Sin(mapYaw * Mathf.Deg2Rad);

            // Scroll & rotate baked map + fog textures cleanly via uvRect + rotation
            // Compensate for oversized mapImage (used so rotating 45 deg never reveals blank corners)
            float overscan = 1f;
            if (mapImage != null && viewportRect.rect.width > 1f)
                overscan = Mathf.Max(1f, mapImage.rectTransform.rect.width / viewportRect.rect.width);

            Vector2 playerUV = region.WorldToMapUV(playerXZ.x, playerXZ.y);
            float uvSpan = (viewRadius * 2f * overscan) / region.worldSizeMeters;
            var uvRect = new Rect(playerUV.x - uvSpan * 0.5f, playerUV.y - uvSpan * 0.5f, uvSpan, uvSpan);

            if (mapImage != null)
            {
                mapImage.uvRect = uvRect;
                mapImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, mapYaw);
            }
            if (fogImage != null)
            {
                fogImage.uvRect = uvRect;
                fogImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, mapYaw);
            }

            // Player arrow
            if (playerArrow != null)
            {
                float arrowZ = RotateWithCamera ? (mapYaw - playerTransform.eulerAngles.y) : -playerTransform.eulerAngles.y;
                playerArrow.localRotation = Quaternion.Euler(0f, 0f, arrowZ);
            }

            // North compass badge orbits edge of minimap
            if (northBadge != null)
            {
                float ang = (90f + mapYaw) * Mathf.Deg2Rad;
                northBadge.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (halfViewPx - 10f);
            }

            // Landmark dots
            for (int i = 0; i < _landmarkDots.Count && i < region.landmarks.Count; i++)
            {
                var rt = _landmarkDots[i];
                Vector2 rel = region.landmarks[i].positionXZ - playerXZ;
                Vector2 rot = RotateOffset(rel, cos, sin) * pxPerMeter;
                bool visible = rot.sqrMagnitude <= (halfViewPx - 6f) * (halfViewPx - 6f);
                rt.gameObject.SetActive(visible);
                if (visible) rt.anchoredPosition = rot;
            }

            // Waypoint marker (clamped to rim so player always knows direction)
            if (_wpActive && waypointDot != null)
            {
                Vector2 wpXZ = new Vector2(streamer.WaypointWorldPos.x, streamer.WaypointWorldPos.z);
                Vector2 rot = RotateOffset(wpXZ - playerXZ, cos, sin) * pxPerMeter;
                float maxR = halfViewPx - 9f;
                if (rot.magnitude > maxR) rot = rot.normalized * maxR;
                waypointDot.anchoredPosition = rot;
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.16f;
                waypointDot.localScale = new Vector3(pulse, pulse, 1f);
            }

            // Update GPS route overlay at ~12 Hz (ultra light on mobile)
            _uiUpdateTimer += Time.unscaledDeltaTime;
            if (_uiUpdateTimer >= 0.08f)
            {
                _uiUpdateTimer = 0f;
                if (_wpActive && routeGraphic != null)
                {
                    var path = streamer.ActiveRouteXZ;
                    _routeLocalPts.Clear();
                    for (int i = 0; i < path.Count; i++)
                        _routeLocalPts.Add(RotateOffset(path[i] - playerXZ, cos, sin) * pxPerMeter);
                    routeGraphic.SetPoints(_routeLocalPts);
                }
            }
        }

        private static Vector2 RotateOffset(Vector2 worldDelta, float cos, float sin)
        {
            return new Vector2(worldDelta.x * cos - worldDelta.y * sin, worldDelta.x * sin + worldDelta.y * cos);
        }

        private void UpdateFooter()
        {
            if (footerText == null) return;
            if (_wpActive)
                footerText.text = $"{_regionName.ToUpper()}  •  {_wpDist:0} m";
            else
                footerText.text = _regionName.ToUpper();
        }

        private void OnDestroy()
        {
            if (SharedBakedTexture != null) Destroy(SharedBakedTexture);
        }
    }
}
