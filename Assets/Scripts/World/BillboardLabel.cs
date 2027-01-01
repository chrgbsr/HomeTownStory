using HomeTownStory.Core;
using UnityEngine;

namespace HomeTownStory.World
{
    /// <summary>
    /// Crisp, camera-facing dark-pill sign that stays readable from up close
    /// and cleanly hides beyond maxDistance so the town never looks cluttered.
    /// </summary>
    public class BillboardLabel : MonoBehaviour
    {
        public float maxDistance = 75f;
        private TextMesh _tm;
        private Transform _bg;

        public static BillboardLabel Attach(Transform parent, string text, float localY, Color textColor, float maxDist = 75f)
        {
            var go = new GameObject("ReadableSign");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, localY, 0f);

            var bl = go.AddComponent<BillboardLabel>();
            bl.maxDistance = maxDist;

            // Dark pill background behind text for instant readability against bright sky
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bg.name = "Bg";
            bg.transform.SetParent(go.transform, false);
            bg.transform.localPosition = new Vector3(0f, 0f, 0.08f);
            float width = Mathf.Clamp(text.Length * 0.42f + 1.4f, 3.2f, 13.5f);
            bg.transform.localScale = new Vector3(width, 1.15f, 0.05f);
            bg.GetComponent<Renderer>().sharedMaterial = Palette.CreateMaterial(Palette.Hex("#10141C"), 0.05f);
            Destroy(bg.GetComponent<Collider>());
            bl._bg = bg.transform;

            var txtGo = new GameObject("Txt");
            txtGo.transform.SetParent(go.transform, false);
            var tm = txtGo.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 42;
            tm.characterSize = 0.19f;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = textColor;
            bl._tm = tm;
            return bl;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            bool vis = d <= maxDistance;
            if (_tm != null) _tm.gameObject.SetActive(vis);
            if (_bg != null) _bg.gameObject.SetActive(vis);
            if (vis)
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
