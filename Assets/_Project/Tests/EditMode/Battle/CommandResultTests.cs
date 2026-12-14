using System;
using Corpanimente.Rules.Battle;
using NUnit.Framework;

namespace Corpanimente.Tests.Battle
{
    public class CommandResultTests
    {
        [Test]
        public void Accept_WhenCalled_ReturnsAcceptedWithNoReason()
        {
            CommandResult result = CommandResult.Accept();

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(RejectReason.None, result.Reason);
        }

        [Test]
        public void Reject_WithReason_ReturnsRejectedWithGivenReason()
        {
            const RejectReason reason = RejectReason.SlotOccupied;

            CommandResult result = CommandResult.Reject(reason);

            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(reason, result.Reason);
        }

        [Test]
        public void Reject_WithNone_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => CommandResult.Reject(RejectReason.None));
        }
    }
}