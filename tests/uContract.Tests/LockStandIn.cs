// This stand-in is compiled for net8.0 only. System.Threading.Lock is in CoreLib from .NET 9, so there the real
// type is used and a second declaration would hide it (CS0436). SharedTypes matches that type by its full name
// (LockFullName), so on net8.0 this stand-in, declared in the test assembly, exercises the rule.
#if !NET9_0_OR_GREATER
#pragma warning disable IDE0130 // The namespace is the point of this type.
namespace System.Threading;

#pragma warning restore IDE0130

internal class Lock;
#endif
