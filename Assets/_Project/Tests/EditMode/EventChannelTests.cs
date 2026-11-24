using NUnit.Framework;
using SecretMission.Core.Events;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    public sealed class EventChannelTests
    {
        [Test]
        public void VoidChannel_Raise_InvokesSubscribers()
        {
            var channel = ScriptableObject.CreateInstance<VoidEventChannelSO>();
            int calls = 0;
            channel.Raised += () => calls++;

            channel.Raise();

            Assert.AreEqual(1, calls);
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void IntChannel_Raise_PassesValue()
        {
            var channel = ScriptableObject.CreateInstance<IntEventChannelSO>();
            int received = -1;
            channel.Raised += value => received = value;

            channel.Raise(3);

            Assert.AreEqual(3, received);
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void IntIntChannel_Raise_PassesCurrentAndMax()
        {
            var channel = ScriptableObject.CreateInstance<IntIntEventChannelSO>();
            (int current, int max) received = default;
            channel.Raised += (current, max) => received = (current, max);

            channel.Raise(2, 5);

            Assert.AreEqual((2, 5), received);
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void Raise_WithoutSubscribers_DoesNotThrow()
        {
            var channel = ScriptableObject.CreateInstance<VoidEventChannelSO>();

            Assert.DoesNotThrow(channel.Raise);
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void Unsubscribe_StopsReceiving()
        {
            var channel = ScriptableObject.CreateInstance<IntEventChannelSO>();
            int calls = 0;
            void Handler(int _) => calls++;
            channel.Raised += Handler;
            channel.Raised -= Handler;

            channel.Raise(1);

            Assert.AreEqual(0, calls);
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void IntChannel_RemembersLastValue_ForLateSubscribers()
        {
            var channel = ScriptableObject.CreateInstance<IntEventChannelSO>();

            Assert.IsFalse(channel.TryGetLast(out _), "Chưa raise → không có giá trị.");
            channel.Raise(7);
            channel.Raise(9);

            Assert.IsTrue(channel.TryGetLast(out int last));
            Assert.AreEqual(9, last);
            channel.ClearLast();
            Assert.IsFalse(channel.TryGetLast(out _));
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void IntIntChannel_RemembersLastPair_ForLateSubscribers()
        {
            var channel = ScriptableObject.CreateInstance<IntIntEventChannelSO>();

            Assert.IsFalse(channel.TryGetLast(out _, out _));
            channel.Raise(40, 100);

            Assert.IsTrue(channel.TryGetLast(out int current, out int max));
            Assert.AreEqual((40, 100), (current, max));
            Object.DestroyImmediate(channel);
        }
    }
}
