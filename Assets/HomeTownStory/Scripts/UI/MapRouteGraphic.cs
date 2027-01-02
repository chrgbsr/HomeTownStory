using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Zero-allocation UI Graphic that renders a crisp GPS route polyline in local RectTransform space
    /// on both the rotating minimap and the interactive full map.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MapRouteGraphic : MaskableGraphic
    {
        [SerializeField] private float lineThickness = 3.5f;
        private readonly List<Vector2> _points = new List<Vector2>(64);

        public void SetThickness(float px)
        {
            lineThickness = Mathf.Max(1.5f, px);
            SetVerticesDirty();
        }

        public void SetPoints(IReadOnlyList<Vector2> localPoints)
        {
            _points.Clear();
            if (localPoints != null)
            {
                for (int i = 0; i < localPoints.Count; i++)
                    _points.Add(localPoints[i]);
            }
            SetVerticesDirty();
        }

        public void ClearPoints()
        {
            if (_points.Count == 0) return;
            _points.Clear();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_points.Count < 2) return;

            float halfT = lineThickness * 0.5f;
            Color32 c = color;

            for (int i = 0; i < _points.Count - 1; i++)
            {
                Vector2 a = _points[i];
                Vector2 b = _points[i + 1];
                Vector2 dir = b - a;
                float len = dir.magnitude;
                if (len < 0.5f) continue;
                Vector2 normal = new Vector2(-dir.y / len, dir.x / len) * halfT;

                int idx = vh.currentVertCount;
                vh.AddVert(a - normal, c, Vector2.zero);
                vh.AddVert(a + normal, c, Vector2.zero);
                vh.AddVert(b + normal, c, Vector2.zero);
                vh.AddVert(b - normal, c, Vector2.zero);
                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx, idx + 2, idx + 3);
            }
        }
    }
}
