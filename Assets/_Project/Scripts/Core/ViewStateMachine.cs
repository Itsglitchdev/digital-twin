using System;
using System.Runtime.ExceptionServices;

namespace DigitalTwin.Core
{
    // Tracks the stable view and allows one transition at a time.
    public sealed class ViewStateMachine
    {
        private int _notificationDepth;

        public event Action Changed;

        public ViewState CurrentState { get; private set; } = ViewState.Home;

        public ViewState? PendingState { get; private set; }

        public bool IsTransitioning => PendingState.HasValue;

        public bool TryBeginTransition(ViewState target)
        {
            try
            {
                return TryBeginTransition(target, null);
            }
            catch
            {
                PendingState = null;
                throw;
            }
        }

        internal bool TryBeginTransition(ViewState target, Action initialize)
        {
            if (_notificationDepth != 0 || IsTransitioning || target == CurrentState ||
                !Enum.IsDefined(typeof(ViewState), target))
                return false;

            PendingState = target;
            initialize?.Invoke();
            NotifyChanged();
            return IsTransitioning;
        }

        public bool CompleteTransition()
        {
            if (!PendingState.HasValue)
                return false;

            ViewState previous = CurrentState;
            ViewState destination = PendingState.Value;
            CurrentState = destination;
            PendingState = null;
            try
            {
                NotifyChanged();
            }
            catch
            {
                CurrentState = previous;
                PendingState = destination;
                throw;
            }
            return true;
        }

        public bool CancelTransition()
        {
            if (!PendingState.HasValue)
                return false;

            PendingState = null;
            NotifyChanged();
            return true;
        }

        private void NotifyChanged()
        {
            var handlers = Changed;
            if (handlers == null)
                return;

            _notificationDepth++;
            try
            {
                Exception firstError = null;
                foreach (Action handler in handlers.GetInvocationList())
                {
                    try
                    {
                        handler();
                    }
                    catch (Exception error)
                    {
                        firstError ??= error;
                    }
                }
                if (firstError != null)
                    ExceptionDispatchInfo.Capture(firstError).Throw();
            }
            finally
            {
                _notificationDepth--;
            }
        }
    }
}
