using UnityEngine;

namespace HomeTownStory.Vehicles
{
    /// <summary>
    /// Attached to road/terrain colliders so WheelColliders apply exact
    /// Section 5 grip multipliers (asphalt 1.0, dirt 0.7, mud 0.5, wet 0.75).
    /// </summary>
    public class SurfaceTag : MonoBehaviour
    {
        [SerializeField] private SurfaceType surfaceType = SurfaceType.Asphalt;
        public SurfaceType SurfaceType => surfaceType;

        public void SetSurface(SurfaceType type) => surfaceType = type;
    }
}
