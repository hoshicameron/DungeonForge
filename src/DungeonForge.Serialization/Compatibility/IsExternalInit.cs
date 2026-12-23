namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Compiler-required marker type for <c>init</c> accessors.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The C# compiler emits references to this type for records and <c>init</c> accessors, but
    /// <c>netstandard2.1</c> does not ship it. Without this declaration the library cannot use records.
    /// </para>
    /// <para>
    /// The declaration is <c>internal</c> and each assembly carries its own copy, because a type defined in one assembly
    /// cannot satisfy the compiler's requirement for another. That also keeps it out of the public API and out of the way
    /// of a runtime that does ship the type: it is never visible to consumers, so there is no duplicate-definition
    /// conflict on .NET 5 and later.
    /// </para>
    /// <para>
    /// This file lives inside the project folder rather than in a shared directory included by MSBuild, so a Unity
    /// project that imports the sources compiles it without any build props (AUD-002). The three copies must stay
    /// byte-identical; a test enforces that.
    /// </para>
    /// </remarks>
    internal static class IsExternalInit
    {
    }
}
