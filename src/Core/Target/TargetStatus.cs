namespace EzController.Core;

public enum TargetState
{
    Waiting,
    Ready,
    Approved,
    Controlled,
    Stopped,
    Failed
}

public sealed record TargetStatus(TargetState State, string Text);
