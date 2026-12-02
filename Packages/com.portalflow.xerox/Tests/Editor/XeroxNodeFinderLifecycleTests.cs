using System.Linq;
using NUnit.Framework;
using PortalFlow.Xerox.Editor;
using PortalFlow.Xerox.VRChat.Editor;

namespace PortalFlow.Xerox.Tests
{
    public sealed class XeroxNodeFinderLifecycleTests
    {
        [Test]
        public void CompatibleDataPinsRequireOppositeDirectionAndType()
        {
            var source = new XeroxNodePin("source", typeof(bool), true);
            var target = new XeroxNodePin("target", typeof(bool), false);
            Assert.That(target.Matches(source), Is.True);
            Assert.That(new XeroxNodePin("target", typeof(string), false).Matches(source), Is.False);
            Assert.That(new XeroxNodePin("target", typeof(bool), true).Matches(source), Is.False);
            Assert.That(new XeroxNodePin("target", null, false, true).Matches(source), Is.False);
        }
    }

}

