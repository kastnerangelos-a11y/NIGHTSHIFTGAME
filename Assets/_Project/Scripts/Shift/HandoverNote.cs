using NightShift.Interaction;

namespace NightShift.Shift
{
    /// <summary>The day shift's handover note. Reading it ticks the task.</summary>
    public class HandoverNote : Readable
    {
        public override void Interact(PlayerInteractor interactor)
        {
            base.Interact(interactor);
            ShiftManager.Instance?.Progress("handover");
        }
    }
}
