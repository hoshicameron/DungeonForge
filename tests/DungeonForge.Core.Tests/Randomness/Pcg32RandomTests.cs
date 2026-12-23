using System;
using System.Collections.Generic;
using DungeonForge.Core.Randomness;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Randomness;

[TestFixture]
public sealed class Pcg32RandomTests
{
    [Test]
    public void SameSeed_ProducesSameSequence()
    {
        var first = new Pcg32Random(12345UL);
        var second = new Pcg32Random(12345UL);

        var firstValues = new List<uint>();
        var secondValues = new List<uint>();
        for (var i = 0; i < 32; i++)
        {
            firstValues.Add(first.NextUInt32());
            secondValues.Add(second.NextUInt32());
        }

        Assert.That(secondValues, Is.EqualTo(firstValues));
    }

    [Test]
    public void NextUInt32_MatchesReferenceSequence()
    {
        // Values produced by an independent reference implementation of PCG32 (XSH-RR). They pin the algorithm:
        // if these change, generated dungeons change and the generator version must be bumped (ADR-0007).
        var random = new Pcg32Random(12345UL);

        Assert.That(
            new[] { random.NextUInt32(), random.NextUInt32(), random.NextUInt32(), random.NextUInt32(), random.NextUInt32() },
            Is.EqualTo(new uint[] { 1411482639, 3165192603, 3360792183, 2433038347, 628889468 }));
    }

    [Test]
    public void NextUInt32_WithZeroSeed_MatchesReferenceSequence()
    {
        var random = new Pcg32Random(0UL);

        Assert.That(
            new[] { random.NextUInt32(), random.NextUInt32(), random.NextUInt32() },
            Is.EqualTo(new uint[] { 3894649422, 2055130073, 2315086854 }));
    }

    [Test]
    public void DifferentSeeds_ProduceDifferentSequences()
    {
        var first = new Pcg32Random(1UL);
        var second = new Pcg32Random(2UL);

        Assert.That(second.NextUInt32(), Is.Not.EqualTo(first.NextUInt32()));
    }

    [Test]
    public void NextInt_MatchesReferenceSequence()
    {
        var random = new Pcg32Random(12345UL);

        Assert.That(
            new[] { random.NextInt(0, 100), random.NextInt(0, 100), random.NextInt(0, 100), random.NextInt(0, 100), random.NextInt(0, 100) },
            Is.EqualTo(new[] { 39, 3, 83, 47, 68 }));
    }

    [Test]
    public void NextInt_StaysWithinBoundsAndCoversTheRange()
    {
        var random = new Pcg32Random(777UL);
        var seen = new HashSet<int>();

        for (var i = 0; i < 1000; i++)
        {
            var value = random.NextInt(10, 20);
            Assert.That(value, Is.InRange(10, 19));
            seen.Add(value);
        }

        Assert.That(seen, Has.Count.EqualTo(10), "Every value in the range must be reachable.");
    }

    [Test]
    public void NextInt_HandlesTheFullIntegerRange()
    {
        // Guards the rejection-sampling threshold: a wrong threshold rejects almost every sample and this call
        // effectively never returns.
        var random = new Pcg32Random(4UL);

        for (var i = 0; i < 8; i++)
        {
            var value = random.NextInt(int.MinValue, int.MaxValue);
            Assert.That(value, Is.LessThan(int.MaxValue));
        }
    }

    [Test]
    public void NextInt_RejectsEmptyOrInvertedRanges()
    {
        var random = new Pcg32Random(1UL);

        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(5, 5));
            TestAssert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(5, 4));
        });
    }

    [Test]
    public void NextDouble_MatchesReferenceSequence()
    {
        var random = new Pcg32Random(12345UL);

        TestAssert.Multiple(() =>
        {
            Assert.That(random.NextDouble(), Is.EqualTo(0.32863641134463251d));
            Assert.That(random.NextDouble(), Is.EqualTo(0.73695383104495704d));
            Assert.That(random.NextDouble(), Is.EqualTo(0.78249540715478361d));
        });
    }

    [Test]
    public void NextDouble_StaysInUnitInterval()
    {
        var random = new Pcg32Random(99UL);

        for (var i = 0; i < 1000; i++)
        {
            var value = random.NextDouble();
            Assert.That(value, Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
        }
    }

    [Test]
    public void NextBool_MatchesReferenceSequence()
    {
        var random = new Pcg32Random(12345UL);
        var values = new List<bool>();
        for (var i = 0; i < 8; i++)
        {
            values.Add(random.NextBool());
        }

        Assert.That(values, Is.EqualTo(new[] { false, false, false, false, true, true, false, true }));
    }

    [Test]
    public void NextIntInclusive_CoversBothBounds()
    {
        var random = new Pcg32Random(31UL);
        var seen = new HashSet<int>();

        for (var i = 0; i < 200; i++)
        {
            var value = random.NextIntInclusive(5, 6);
            Assert.That(value, Is.InRange(5, 6));
            seen.Add(value);
        }

        TestAssert.Multiple(() =>
        {
            Assert.That(seen, Is.EquivalentTo(new[] { 5, 6 }));
            Assert.That(random.NextIntInclusive(7, 7), Is.EqualTo(7), "A single-value range must be allowed.");
            TestAssert.Throws<ArgumentOutOfRangeException>(() => random.NextIntInclusive(7, 6));
        });
    }
}
