namespace HomeTownStory.Player
{
    public enum PlayerState
    {
        Idle,
        Walk,
        Run,
        Sprint,
        Crouch,
        Jump,
        Fall,
        Vault,
        Swim,
        Dive,
        GetUp
    }

    /// <summary>
    /// Zero-allocation explicit Finite State Machine for the Player actor.
    /// </summary>
    public sealed class PlayerStateMachine
    {
        public PlayerState Current { get; private set; } = PlayerState.Idle;
        public PlayerState Previous { get; private set; } = PlayerState.Idle;
        public float TimeInState { get; private set; }

        public bool TryTransition(PlayerState next)
        {
            if (Current == next) return false;
            Previous = Current;
            Current = next;
            TimeInState = 0f;
            return true;
        }

        public void Tick(float deltaTime)
        {
            TimeInState += deltaTime;
        }
    }
}
