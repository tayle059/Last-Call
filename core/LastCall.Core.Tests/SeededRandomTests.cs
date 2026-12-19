using System;
using System.Collections.Generic;
using LastCall.Core;
using NUnit.Framework;

namespace LastCall.Core.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void MatchesSplitMix64ReferenceVector()
        {
            var r = new SeededRandom(1234567UL);
            Assert.That(r.NextUInt64(), Is.EqualTo(6457827717110365317UL));
            Assert.That(r.NextUInt64(), Is.EqualTo(3203168211198807973UL));
            Assert.That(r.NextUInt64(), Is.EqualTo(9817491932198370423UL));
        }

        [Test]
        public void FloatsStayInRange()
        {
            var r = new SeededRandom(1);
            for (int i = 0; i < 100_000; i++)
                Assert.That(r.NextFloat(), Is.InRange(0f, 0.99999994f));
        }

        [Test]
        public void RangeCoversBothEndsAndNeverReachesMax()
        {
            var r = new SeededRandom(2);
            var seen = new HashSet<int>();
            for (int i = 0; i < 10_000; i++) seen.Add(r.Range(3, 6));
            Assert.That(seen, Is.EquivalentTo(new[] { 3, 4, 5 }));
        }

        [Test]
        public void RangeRejectsEmptyInterval() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandom(3).Range(5, 5));

        [Test]
        public void ForkIsRepeatableIndependentAndLeavesParentAlone()
        {
            var a = new SeededRandom(9);
            var b = new SeededRandom(9);
            ulong heights = a.Fork("heights").NextUInt64();
            Assert.That(b.Fork("heights").NextUInt64(), Is.EqualTo(heights));
            Assert.That(a.Fork("lamps").NextUInt64(), Is.Not.EqualTo(heights));
            Assert.That(a.NextUInt64(), Is.EqualTo(new SeededRandom(9).NextUInt64()));
        }
    }
}
