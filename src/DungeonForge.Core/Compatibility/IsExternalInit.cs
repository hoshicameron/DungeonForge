namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Compiler-required marker type for <c>init</c> accessors.
    /// </summary>
    /// <remarks>
    /// The C# compiler emits references to this type for records and <c>init</c> accessors, but
    /// <c>netstandard2.1</c> does not ship it. Without this declaration the library cannot use records.
    /// </remarks>
    internal static class IsExternalInit
    {
    }
}
