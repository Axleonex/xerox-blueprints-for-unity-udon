using System;
using System.Linq;
using NUnit.Framework;
using PortalFlow.Xerox.Editor;
using PortalFlow.Xerox.VRChat.Editor;

namespace PortalFlow.Xerox.Tests
{
    public sealed class XeroxNodeSearchTests
    {
        [TestCase("when someone presses this", "Event_Interact")]
        [TestCase("when world starts", "Event_Start")]
        [TestCase("when a player joins", "Event_OnPlayerJoined")]
        [TestCase("turn this object off", ".__SetActive__")]
        [TestCase("check if true", "Branch")]
        [TestCase("wait three seconds", ".__SendCustomEventDelayedSeconds__")]
        [TestCase("run this next frame", ".__SendCustomEventDelayedFrames__")]
        [TestCase("call another behaviour", ".__SendCustomEvent__")]
        [TestCase("send an event to the owner", ".__SendCustomNetworkEvent__")]
        [TestCase("see who owns this object", ".__GetOwner__")]
        [TestCase("push synced state to players", ".__RequestSerialization__")]
        public void FindsIntent(string query, string expected)
        {
            var hits = XeroxUdonNodeCatalog.Current.Find(query, limit: 3);
            Assert.That(hits.Any(entry => entry.Id.Contains(expected)), Is.True, query);
        }

        [Test]
        public void FullIdsResolveAndUnknownIdsStayUnknown()
        {
            var search = XeroxUdonNodeCatalog.Current;
            foreach (var entry in search.Entries)
                Assert.That(search.Exact(entry.Id), Is.SameAs(entry));
            Assert.That(search.Exact("XeroxMissingStockDefinition"), Is.Null);
            Assert.That(search.Entries.Count(entry => entry.Help != null), Is.GreaterThanOrEqualTo(30));
        }

        [Test]
        public void DirectionAndTypeFilterDataPins()
        {
            var output = new XeroxNodePin("value", typeof(bool), true);
            var search = XeroxUdonNodeCatalog.Current;
            var hits = search.Find("Branch", output, 3);
            Assert.That(hits.Select(entry => entry.Id), Does.Contain("Branch"));
            Assert.That(hits.All(entry => entry.Pins.Any(pin => pin.Matches(output))), Is.True);
        }
    }
}

