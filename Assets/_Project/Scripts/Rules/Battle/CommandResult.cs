using System;

namespace Corpanimente.Rules.Battle
{
    /// <summary>The answer to a battle command request: accepted, or rejected with a reason.</summary>
    public sealed class CommandResult
    {
        public bool Accepted { get; }
        public RejectReason Reason { get; }

        private CommandResult(bool accepted, RejectReason reason)
        {
            Accepted = accepted;
            Reason = reason;
        }

        public static CommandResult Accept()
        {
            return new CommandResult(true, RejectReason.None);
        }

        public static CommandResult Reject(RejectReason reason)
        {
            if (reason == RejectReason.None)
            {
                throw new ArgumentException("A rejection must have a reason.", nameof(reason));
            }

            return new CommandResult(false, reason);
        }
    }
}