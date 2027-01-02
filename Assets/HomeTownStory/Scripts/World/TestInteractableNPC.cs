using UnityEngine;
using HomeTownStory.Core;

namespace HomeTownStory.World
{
    /// <summary>
    /// Phase 1 test NPC demonstrating strict interaction-only dialogue/voice.
    /// NEVER speaks passively or overlaps other voices.
    /// </summary>
    public class TestInteractableNPC : MonoBehaviour, IInteractable
    {
        [SerializeField] private string speakerName = "Ramesh (Test Guide)";
        [SerializeField, TextArea] private string[] lines =
        {
            "Namaste Veer! Welcome to the Kushalgarh Phase 1 test ground.",
            "Try the 5 m and 8 m platforms to test fall damage — and dive into the deep pool to cancel it!",
            "Notice I ONLY speak when you tap TALK. Zero overlapping TTS!"
        };
        [SerializeField] private AudioClip[] voiceClips;

        private int _lineIndex;

        public string PromptText => "TALK";

        public void OnInteract(Transform actor)
        {
            if (actor != null)
            {
                Vector3 toActor = actor.position - transform.position;
                toActor.y = 0f;
                if (toActor.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(toActor.normalized, Vector3.up);
            }

            if (lines == null || lines.Length == 0) return;
            string line = lines[_lineIndex % lines.Length];
            AudioClip clip = (voiceClips != null && _lineIndex % lines.Length < voiceClips.Length)
                ? voiceClips[_lineIndex % lines.Length]
                : null;
            _lineIndex++;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayInteractionDialogue(speakerName, line, clip);
        }
    }
}
