using System;

namespace DigitalTwin.Core
{
    // Tracks the current view and allows one transition at a time
    public sealed class ViewStateMachine
    {
        public event Action Changed;

        public ViewState CurrentState { get; private set; } = ViewState.Home;

        public ViewState? PendingState { get; private set; }

        public bool IsTransitioning => PendingState.HasValue;

        public bool TryBeginTransition(ViewState target)
        {
            if (IsTransitioning || target == CurrentState || !Enum.IsDefined(typeof(ViewState), target))
                return false;

            PendingState = target;
            Changed?.Invoke();
            return true;
        }

        public bool CompleteTransition()
        {
            if (!PendingState.HasValue)
                return false;

            CurrentState = PendingState.Value;
            PendingState = null;
            Changed?.Invoke();
            return true;
        }

        public bool CancelTransition()
        {
            if (!PendingState.HasValue)
                return false;

            PendingState = null;
            Changed?.Invoke();
            return true;
        }
    }
}
