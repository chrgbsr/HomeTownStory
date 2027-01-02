using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Input;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Serializable fast-travel button action (works in Android builds, unlike Editor lambdas).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class FastTravelButton : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 destination;

        public void Configure(Transform actor, Vector3 dest)
        {
            target = actor;
            destination = dest;
            GetComponent<Button>().onClick.RemoveAllListeners();
            GetComponent<Button>().onClick.AddListener(Teleport);
        }

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Teleport);
        }

        public void Teleport()
        {
            if (target == null) return;
            Transform root = target.parent != null ? target.root : target;
            var cc = root.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            root.position = destination;
            if (cc != null) cc.enabled = true;
            InputManager.Instance?.ResetAllInputs();
        }
    }
}
