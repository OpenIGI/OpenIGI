namespace OpenIGI.Game.Ai.Stealth;

/// <content>The torch a guard lights to search or fight in the dark. <b>Not retail.</b></content>
public sealed partial class GuardMind
{
    /// <summary>Gets a value indicating whether his torch is lit: he searches or fights where it is dark.</summary>
    public bool TorchOn { get; private set; }

    // His torch: out while nothing is the matter, by a body and on his run to the alarm; otherwise lit where the light he
    // stands in at this hour is poor, and put out again only in a good deal more of it, looked at twice a second.
    private void CarryTorch(int tick)
    {
        if (Tier < StealthTier.Searching || !_agent.Alive || Step is StealthStep.CheckBody or StealthStep.RaiseAlarm)
        {
            TorchOn = false;
        }
        else if (tick % Tuning.TorchCheckTicks == 0)
        {
            TorchOn = _agent.LightHere < (TorchOn ? Tuning.TorchOffLight : Tuning.TorchOnLight);
        }
    }
}
