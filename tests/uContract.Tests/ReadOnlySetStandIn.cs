// This stand-in is compiled for net8.0 only. System.Collections.ObjectModel.ReadOnlySet<T> is in the framework
// from .NET 9, so there the real type is used and a second declaration would hide it (CS0436).
// Contract.EnsureImmutableCollection matches that type by its full name (ReadOnlySetFullName), so on net8.0 this
// stand-in, declared in the test assembly, exercises the rule.
#if !NET9_0_OR_GREATER
#pragma warning disable IDE0130 // The namespace is the point of this type.
namespace System.Collections.ObjectModel;

#pragma warning restore IDE0130

internal class ReadOnlySet<T>(ISet<T> set) : IEnumerable<T>
{
    public IEnumerator<T> GetEnumerator()
    {
        return set.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
#endif
