using UnityEngine;
using HomeTownStory.Player;

namespace HomeTownStory.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class WaterVolume : MonoBehaviour
    {
        private BoxCollider _col;

        private void Awake()
        {
            _col = GetComponent<BoxCollider>();
            _col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out var player))
            {
                float surfaceY = _col.bounds.max.y;
                float floorY = _col.bounds.min.y;
                player.EnterWater(surfaceY, floorY);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out var player))
                player.ExitWater();
        }
    }
}
