using System;
using NUnit.Framework;

namespace DungeonForge.Unity.Compatibility.Tests;

/// <summary>
/// Thin wrappers around NUnit assertions that take a typed <see cref="Action"/>.
/// </summary>
/// <remarks>
/// NUnit 4 exposes both <c>TestDelegate</c> and <see cref="Action"/> overloads of <c>Assert.Throws</c> and
/// <c>Assert.Multiple</c>. A lambda converts to both, so every call site would be ambiguous (CS0121). Passing an
/// <see cref="Action"/> variable resolves the overload once, here, instead of casting at each assertion.
/// </remarks>
internal static class TestAssert
{
    public static TException Throws<TException>(Action action)
        where TException : Exception => Assert.Throws<TException>(action)!;

    public static void Multiple(Action action) => Assert.Multiple(action);
}
