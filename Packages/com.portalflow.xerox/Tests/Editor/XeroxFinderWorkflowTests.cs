using System.Linq;
using NUnit.Framework;
using PortalFlow.Xerox.Editor;
using PortalFlow.Xerox.VRChat.Editor;

namespace PortalFlow.Xerox.Tests
{
    public sealed class XeroxFinderWorkflowTests
    {
        [TestCase("keep the door open for late joiners", "xerox.behavior.syncedDoor")]
        [TestCase("editable cooldown", "xerox.recipe.cooldown")]
        public void WorkflowIntentFindsTheRightKind(string query, string id)
        {
            var search = XeroxNodeFinderWindow.BuildSearch(XeroxUdonNodeCatalog.Current);
            var first = search.Find(query, limit: 1).Single();
            Assert.That(first.Id, Is.EqualTo(id));
            Assert.That(first.CanPlace, Is.False);
            Assert.That(first.Help.summary, Is.Not.Empty);
        }
    }
}

