using UnityEngine;

namespace HomeTownStory.World
{
    public interface IInteractable
    {
        string PromptText { get; }
        void OnInteract(Transform actor);
    }
}
