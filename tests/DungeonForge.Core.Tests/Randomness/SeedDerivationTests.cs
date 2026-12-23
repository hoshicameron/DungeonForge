using System;
using System.Collections.Generic;
using DungeonForge.Core.Randomness;
using NUnit.Framework;

namespace DungeonForge.Core.Tests.Randomness;

[TestFixture]
public sealed class SeedDerivationTests
{
    [Test]
    public void Derive_MatchesReferenceValues()
    {
        // Computed by an independent implementation. Pinning them proves the derivation is stable across processes and
        // runtimes; a change here changes generated dungeons and requires a generator version bump.
        TestAssert.Multiple(() =>
        {
            Assert.That(SeedDerivation.Derive(12345UL, "layout.placement"), Is.EqualTo(8335203388256261122UL));
            Assert.That(SeedDerivation.Derive(12345UL, "graph.connectivity"), Is.EqualTo(7612668794220001856UL));
            Assert.That(SeedDerivation.Derive(12345UL, "rooms.roles"), Is.EqualTo(12997601296789239860UL));
            Assert.That(SeedDerivation.Derive(0UL, "x"), Is.EqualTo(3711637726795544975UL));
        });
    }

    [Test]
    public void Derive_IsRepeatable()
    {
        var first = SeedDerivation.Derive(42UL, "stage");
        var second = SeedDerivation.Derive(42UL, "stage");

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void Derive_IsSensitiveToBothInputs()
    {
        TestAssert.Multiple(() =>
        {
            Assert.That(SeedDerivation.Derive(42UL, "a"), Is.Not.EqualTo(SeedDerivation.Derive(42UL, "b")));
            Assert.That(SeedDerivation.Derive(42UL, "a"), Is.Not.EqualTo(SeedDerivation.Derive(43UL, "a")));
            Assert.That(SeedDerivation.Derive(0UL, "a"), Is.Not.EqualTo(SeedDerivation.Derive(0UL, "A")));
        });
    }

    [Test]
    public void Derive_ProducesDistinctSeedsForManyStageIds()
    {
        var seen = new HashSet<ulong>();
        for (var i = 0; i < 2000; i++)
        {
            seen.Add(SeedDerivation.Derive(7UL, "stage-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        Assert.That(seen, Has.Count.EqualTo(2000), "Derived seeds must not collide for distinct stage identifiers.");
    }

    [Test]
    public void Derive_RejectsMissingIdentifiers()
    {
        TestAssert.Multiple(() =>
        {
            TestAssert.Throws<ArgumentNullException>(() => SeedDerivation.Derive(1UL, null!));
            TestAssert.Throws<ArgumentException>(() => SeedDerivation.Derive(1UL, string.Empty));
        });
    }
}
