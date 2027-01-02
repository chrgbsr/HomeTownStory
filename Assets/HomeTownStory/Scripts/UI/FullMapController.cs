using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.Input;
using HomeTownStory.World;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Interactive full-screen region map with zoom, drag pan, fog of exploration,
    /// tap-to-place GPS waypoint, road-snapped route line, landmark icons, and OSM attribution credit.
    /// </summary>
    public class FullMapController : MonoBehaviour, IPointerClickHandler, IDragHandler, IBeginDragHandler
    {
        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private WorldChunkStreamer streamer;
        [SerializeField] private MinimapController minimap;
        [SerializeField] private Transform playerTransform;

        [Header("Map Layers")]
        [SerializeField] private RectTransform mapContentRect;
        [SerializeField] private RawImage mapImage;
        [SerializeField] private RawImage fogImage;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform waypointMarker;
        [SerializeField] private MapRouteGraphic routeGraphic;
        [SerializeField] private RectTransform iconLayer;

        [Header("HUD Text")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text attributionText;
        [SerializeField] private Text rotateModeText;

        private readonly List<RectTransform> _landmarkMarkers = new List<RectTransform>(32);
        private readonly List<Vector2> _routeLocal = new List<Vector2>(64);
        private float _zoom = 1.0f;
        private Vector2 _panOffset = Vector2.zero;
        private bool _dragMoved;
        private bool _isOpen;

        public void Bind(
            GameObject root,
            WorldChunkStreamer worldStreamer,
            MinimapController mini,
            Transform player,
            RectTransform contentRect,
            RawImage mapImg,
            RawImage fogImg,
            RectTransform pMarker,
            RectTransform wpMarker,
            MapRouteGraphic route,
            RectTransform icons,
            Text title,
            Text status,
            Text attribution,
            Text rotateTxt)
        {
            panelRoot = root;
            streamer = worldStreamer;
            minimap = mini;
            playerTransform = player;
            mapContentRect = contentRect;
            mapImage = mapImg;
            fogImage = fogImg;
            playerMarker = pMarker;
            waypointMarker = wpMarker;
            routeGraphic = route;
            iconLayer = icons;
            titleText = title;
            statusText = status;
            attributionText = attribution;
            rotateModeText = rotateTxt;
        }

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void RefreshRegionTexture(Texture2D bakedTex, TownRegionData region)
        {
            if (mapImage != null) mapImage.texture = bakedTex;
            if (fogImage != null && streamer != null && streamer.FogOfWar != null)
                fogImage.texture = streamer.FogOfWar.FogTexture;
            if (titleText != null && region != null)
                titleText.text = $"{region.displayName.ToUpper()}  MAP";
            if (attributionText != null && region != null)
                attributionText.text = region.attributionCredit;
            RebuildLandmarkIcons(region);
        }

        public void Open()
        {
            if (panelRoot == null) return;
            _isOpen = true;
            panelRoot.SetActive(true);
            InputManager.Instance?.ResetAllInputs();
            if (streamer != null && streamer.ActiveRegion != null && minimap != null && minimap.SharedBakedTexture != null)
                RefreshRegionTexture(minimap.SharedBakedTexture, streamer.ActiveRegion);
            ApplyTransform();
            RefreshMarkersAndRoute();
            EventBus.Publish(new FullMapToggledEvent(true));
        }

        public void Close()
        {
            if (panelRoot == null) return;
            _isOpen = false;
            panelRoot.SetActive(false);
            EventBus.Publish(new FullMapToggledEvent(false));
        }

        public void ZoomIn()
        {
            float maxZ = streamer != null && streamer.Config != null ? streamer.Config.fullMapMaxZoom : 4f;
            _zoom = Mathf.Clamp(_zoom * 1.35f, 1f, maxZ);
            ApplyTransform();
            RefreshMarkersAndRoute();
        }

        public void ZoomOut()
        {
            float minZ = streamer != null && streamer.Config != null ? streamer.Config.fullMapMinZoom : 1f;
            _zoom = Mathf.Clamp(_zoom / 1.35f, minZ, 4f);
            ClampPan();
            ApplyTransform();
            RefreshMarkersAndRoute();
        }

        public void ToggleMinimapRotate()
        {
            if (minimap == null) return;
            minimap.RotateWithCamera = !minimap.RotateWithCamera;
            if (rotateModeText != null)
                rotateModeText.text = minimap.RotateWithCamera ? "ROTATE" : "NORTH UP";
        }

        public void ClearWaypoint()
        {
            streamer?.ClearWaypoint();
            RefreshMarkersAndRoute();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragMoved = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isOpen || mapContentRect == null) return;
            _dragMoved = true;
            _panOffset += eventData.delta;
            ClampPan();
            ApplyTransform();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_isOpen || _dragMoved || mapContentRect == null || streamer == null || streamer.ActiveRegion == null)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapContentRect, eventData.position, eventData.pressEventCamera, out var localPt))
                return;

            Rect r = mapContentRect.rect;
            if (r.width <= 1f || r.height <= 1f) return;
            Vector2 uv = new Vector2((localPt.x - r.xMin) / r.width, (localPt.y - r.yMin) / r.height);
            if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) return;

            Vector2 worldXZ = streamer.ActiveRegion.MapUVToWorldXZ(uv);
            string label = FindNearestLandmarkLabel(streamer.ActiveRegion, worldXZ, 60f) ?? "GPS Waypoint";
            streamer.SetWaypoint(worldXZ, label);
            RefreshMarkersAndRoute();
        }

        private string FindNearestLandmarkLabel(TownRegionData region, Vector2 worldXZ, float maxDist)
        {
            float bestSq = maxDist * maxDist;
            string best = null;
            for (int i = 0; i < region.landmarks.Count; i++)
            {
                float dSq = (region.landmarks[i].positionXZ - worldXZ).sqrMagnitude;
                if (dSq < bestSq) { bestSq = dSq; best = region.landmarks[i].label; }
            }
            return best;
        }

        private void RebuildLandmarkIcons(TownRegionData region)
        {
            if (iconLayer == null) return;
            for (int i = 0; i < _landmarkMarkers.Count; i++)
                if (_landmarkMarkers[i] != null) Destroy(_landmarkMarkers[i].gameObject);
            _landmarkMarkers.Clear();
            if (region == null) return;

            for (int i = 0; i < region.landmarks.Count; i++)
            {
                var lm = region.landmarks[i];
                var go = new GameObject($"FullLM_{lm.id}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(iconLayer, false);
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(12f, 12f);
                var img = go.GetComponent<Image>();
                img.color = lm.iconColor;
                img.raycastTarget = false;

                var labelGo = new GameObject("Lbl", typeof(RectTransform), typeof(Text));
                labelGo.transform.SetParent(go.transform, false);
                var lrt = labelGo.GetComponent<RectTransform>();
                lrt.anchoredPosition = new Vector2(0f, -12f);
                lrt.sizeDelta = new Vector2(120f, 18f);
                var txt = labelGo.GetComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.fontSize = 11;
                txt.color = Color.white;
                txt.alignment = TextAnchor.UpperCenter;
                txt.raycastTarget = false;
                txt.text = lm.label;
                _landmarkMarkers.Add(rt);
            }
        }

        private void Update()
        {
            if (!_isOpen) return;
            RefreshMarkersAndRoute();
        }

        private void RefreshMarkersAndRoute()
        {
            if (streamer == null || streamer.ActiveRegion == null || mapContentRect == null) return;
            var region = streamer.ActiveRegion;
            Rect r = mapContentRect.rect;

            if (playerMarker != null && playerTransform != null)
            {
                Vector2 puv = region.WorldToMapUV(playerTransform.position.x, playerTransform.position.z);
                playerMarker.anchoredPosition = UvToLocal(puv, r);
                playerMarker.localRotation = Quaternion.Euler(0f, 0f, -playerTransform.eulerAngles.y);
            }

            for (int i = 0; i < _landmarkMarkers.Count && i < region.landmarks.Count; i++)
            {
                Vector2 luv = region.WorldToMapUV(region.landmarks[i].positionXZ.x, region.landmarks[i].positionXZ.y);
                _landmarkMarkers[i].anchoredPosition = UvToLocal(luv, r);
            }

            if (waypointMarker != null)
            {
                waypointMarker.gameObject.SetActive(streamer.HasWaypoint);
                if (streamer.HasWaypoint)
                {
                    Vector2 wuv = region.WorldToMapUV(streamer.WaypointWorldPos.x, streamer.WaypointWorldPos.z);
                    waypointMarker.anchoredPosition = UvToLocal(wuv, r);
                }
            }

            if (routeGraphic != null)
            {
                if (streamer.HasWaypoint)
                {
                    _routeLocal.Clear();
                    var path = streamer.ActiveRouteXZ;
                    for (int i = 0; i < path.Count; i++)
                        _routeLocal.Add(UvToLocal(region.WorldToMapUV(path[i].x, path[i].y), r));
                    routeGraphic.SetPoints(_routeLocal);
                }
                else
                {
                    routeGraphic.ClearPoints();
                }
            }

            if (statusText != null)
            {
                float exploredPct = streamer.FogOfWar != null ? streamer.FogOfWar.ExploredFraction * 100f : 0f;
                string wp = streamer.HasWaypoint ? $"  •  {streamer.WaypointLabel} ({streamer.WaypointDistanceMeters:0} m)" : "  •  Tap map to set GPS waypoint";
                statusText.text = $"Explored {exploredPct:0}%  •  Chunks {streamer.LoadedChunkCount}{wp}";
            }
        }

        private static Vector2 UvToLocal(Vector2 uv, Rect rect)
        {
            return new Vector2((uv.x - 0.5f) * rect.width, (uv.y - 0.5f) * rect.height);
        }

        private void ApplyTransform()
        {
            if (mapContentRect == null) return;
            mapContentRect.localScale = new Vector3(_zoom, _zoom, 1f);
            mapContentRect.anchoredPosition = _panOffset;
        }

        private void ClampPan()
        {
            float maxPan = (_zoom - 1f) * 260f;
            _panOffset.x = Mathf.Clamp(_panOffset.x, -maxPan, maxPan);
            _panOffset.y = Mathf.Clamp(_panOffset.y, -maxPan, maxPan);
        }
    }
}
