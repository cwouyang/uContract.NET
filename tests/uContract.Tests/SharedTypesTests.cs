using System.Collections.Frozen;
using System.ComponentModel;
using System.Net.Http;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace uContract.Tests;

public sealed class SharedTypesTests
{
    public static TheoryData<string, Func<object>> ListedTypeInstances =>
        new()
        {
            { "string", () => new string('a', 3) },
            { "Delegate", () => (Action)(() => { }) },
            { "Type", () => typeof(int) },
            { "MemberInfo", () => typeof(string).GetMethod(nameof(string.Trim), Type.EmptyTypes)! },
            { "Assembly", () => typeof(object).Assembly },
            { "Module", () => typeof(object).Module },
            { "Pointer", NullIntPointer },
            { "Stream", () => new MemoryStream() },
            { "WaitHandle", () => new ManualResetEvent(initialState: false) },
            { "CancellationTokenSource", () => new CancellationTokenSource() },
            { "Thread", () => new Thread(() => { }) },
            { "Timer", () => new Timer(_ => { }) },
            { "SynchronizationContext", () => new SynchronizationContext() },
            { "SemaphoreSlim", () => new SemaphoreSlim(1) },
            { "ManualResetEventSlim", () => new ManualResetEventSlim() },
            { "CountdownEvent", () => new CountdownEvent(1) },
            { "ReaderWriterLockSlim", () => new ReaderWriterLockSlim() },
            { "Barrier", () => new Barrier(1) },
            { "ThreadLocal<T>", () => new ThreadLocal<int>() },
            { "Task", () => Task.CompletedTask },
            { "Lazy<T>", () => new Lazy<int>(() => 1) },
            { "WeakReference", () => new WeakReference(new object()) },
            { "WeakReference<T>", () => new WeakReference<object>(new object()) },
            { "ConditionalWeakTable<TKey, TValue>", () => new ConditionalWeakTable<object, object>() },
            { "Component", () => new Component() },
            { "HttpMessageHandler", () => new HttpClientHandler() },
            { "HttpClient", () => new HttpClient() },
            { "Socket", () => new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) },
            { "Regex", () => new Regex("^a+$", RegexOptions.None, TimeSpan.FromSeconds(1)) },
            { "AsyncLocal<T>", () => new AsyncLocal<int>() },
        };

    [Theory]
    [MemberData(nameof(ListedTypeInstances))]
    public void IsShared_WhenTypeIsListed_ReturnsTrue(string listedType, Func<object> createInstance)
    {
        object instance = createInstance();

        try
        {
            Assert.True(SharedTypes.IsShared(instance.GetType()), $"{listedType}: {instance.GetType()}");
        }
        finally
        {
            (instance as IDisposable)?.Dispose();
        }
    }

    public static TheoryData<string, Func<object>> CategoryInstances =>
        new()
        {
            { "SafeHandle", () => new SafeFileHandle(IntPtr.Zero, ownsHandle: false) },
            { "CriticalHandle", () => new InvalidCriticalHandle() },
            { "frozen set", () => new List<int> { 1, 2 }.ToFrozenSet() },
            {
                "frozen dictionary",
                () =>
                    new Dictionary<string, int>(StringComparer.Ordinal) { ["a"] = 1 }.ToFrozenDictionary(
                        StringComparer.Ordinal
                    )
            },
            { "comparer stored by new HashSet<string>()", StoredStringSetComparer },
            { "StringComparer.OrdinalIgnoreCase", () => StringComparer.OrdinalIgnoreCase },
            { "Comparer<string>.Default", () => Comparer<string>.Default },
        };

    [Theory]
    [MemberData(nameof(CategoryInstances))]
    public void IsShared_WhenTypeBelongsToASharedCategory_ReturnsTrue(string category, Func<object> createInstance)
    {
        object instance = createInstance();

        try
        {
            Assert.True(SharedTypes.IsShared(instance.GetType()), $"{category}: {instance.GetType()}");
        }
        finally
        {
            (instance as IDisposable)?.Dispose();
        }
    }

    // The rule matches the full name System.Threading.Lock. On net8.0 that type does not exist, so LockStandIn.cs
    // declares one with that full name; from .NET 9 it is the real type.
    [Theory]
    [InlineData(typeof(System.Threading.Lock))]
#if !NET9_0_OR_GREATER
    // System.Threading.Lock is sealed from .NET 9 (CS0509), so a derived class exists only against the net8.0 stand-in.
    [InlineData(typeof(DerivedLock))]
#endif
    public void IsShared_WhenTypeIsNamedSystemThreadingLockOrDerivesFromIt_ReturnsTrue(Type type)
    {
        Assert.True(SharedTypes.IsShared(type));
    }

    [WindowsFact]
    public void IsShared_WhenTypeIsAComImport_ReturnsTrue()
    {
        Assert.True(typeof(ImportedComClass).IsCOMObject);

        Assert.True(SharedTypes.IsShared(typeof(ImportedComClass)));
    }

    [Fact]
    public void IsShared_WhenTypeIsTheSourceGeneratedComObject_ReturnsTrue()
    {
        Assert.True(SharedTypes.IsShared(typeof(ComObject)));
    }

    [Theory]
    [InlineData(typeof(List<int>))]
    [InlineData(typeof(Elem))]
    [InlineData(typeof(object))]
    [InlineData(typeof(UserStringComparer))]
    public void IsShared_WhenTypeIsAnOrdinaryValueHolder_ReturnsFalse(Type type)
    {
        Assert.False(SharedTypes.IsShared(type));
    }

    [Fact]
    public unsafe void IsShared_WhenTypeIsAnArrayOfPointers_ReturnsFalse()
    {
        Assert.False(SharedTypes.IsShared(typeof(int*[])));
    }

    // The runtime cannot tell the namespace of this type, so it is not a row of a theory above.
    [Fact]
    public unsafe void IsShared_WhenTypeIsAnArrayOfFunctionPointers_ReturnsFalse()
    {
        Assert.False(SharedTypes.IsShared(typeof(delegate* <void>[])));
    }

    // The runtime looks for the namespace of an array type in its innermost element type.
    [Fact]
    public unsafe void IsShared_WhenTypeIsAnArrayOfArraysOfFunctionPointers_ReturnsFalse()
    {
        Assert.False(SharedTypes.IsShared(typeof(delegate* <void>[][])));
    }

    [Fact]
    public unsafe void IsShared_WhenTypeIsAnArrayOfUnmanagedFunctionPointers_ReturnsFalse()
    {
        Assert.False(SharedTypes.IsShared(typeof(delegate* unmanaged<void>[])));
    }

    // Of the types declared in System.Collections.Frozen, the classes that are not array types are shared: a
    // value type declared there is not, and an array whose element type is declared there is not. An array
    // of a type that another rule shares is not shared either.
    [Theory]
    [InlineData("FrozenSet<int>[]", typeof(FrozenSet<int>[]), false)]
    [InlineData("FrozenSet<int>[][]", typeof(FrozenSet<int>[][]), false)]
    [InlineData("FrozenSet<int>[,]", typeof(FrozenSet<int>[,]), false)]
    [InlineData("FrozenDictionary<string, int>[]", typeof(FrozenDictionary<string, int>[]), false)]
    [InlineData("FrozenSet<int>.Enumerator", typeof(FrozenSet<int>.Enumerator), false)]
    [InlineData("FrozenDictionary<string, int>.Enumerator", typeof(FrozenDictionary<string, int>.Enumerator), false)]
    [InlineData("FrozenSet<int>.Enumerator[]", typeof(FrozenSet<int>.Enumerator[]), false)]
    [InlineData("FrozenNamespaceValue[]", typeof(FrozenNamespaceValue[]), false)]
    [InlineData("FrozenNamespaceStruct", typeof(FrozenNamespaceStruct), false)]
    [InlineData("FrozenNamespaceStruct[]", typeof(FrozenNamespaceStruct[]), false)]
    [InlineData("FrozenNamespaceEnum", typeof(FrozenNamespaceEnum), false)]
    [InlineData("FrozenNamespaceEnum[]", typeof(FrozenNamespaceEnum[]), false)]
    [InlineData("int[]", typeof(int[]), false)]
    [InlineData("Stream[]", typeof(Stream[]), false)]
    [InlineData("Task[]", typeof(Task[]), false)]
    [InlineData("StringComparer[]", typeof(StringComparer[]), false)]
    [InlineData("Regex[]", typeof(Regex[]), false)]
    [InlineData("FrozenNamespaceValue", typeof(FrozenNamespaceValue), true)]
    [InlineData("FrozenSet<int>", typeof(FrozenSet<int>), true)]
    public void IsShared_WhenTypeIsAnArrayOrIsDeclaredInTheFrozenNamespace_SharesOnlyAClassThatIsNotAnArray(
        string typeName,
        Type type,
        bool expected
    )
    {
        bool shared = SharedTypes.IsShared(type);

        Assert.True(expected == shared, $"{typeName}: IsShared is {shared}");
    }

    [Fact]
    public void IsFrozenSetOrDictionary_WhenTypeIsAnArrayOfFrozenSets_ReturnsFalse()
    {
        Assert.False(SharedTypes.IsFrozenSetOrDictionary(typeof(FrozenSet<int>[])));
    }

    [Fact]
    public unsafe void IsShared_WhenTypeIsAnArrayOfPointersToAStructInTheFrozenNamespace_ReturnsFalse()
    {
        Assert.False(SharedTypes.IsShared(typeof(FrozenNamespaceStruct*[])));
    }

    // The runtime looks for the namespace of an array type in its innermost element type, which is the
    // struct here.
    [Fact]
    public unsafe void IsShared_WhenTypeIsAnArrayOfArraysOfPointersToAStructInTheFrozenNamespace_ReturnsFalse()
    {
        Assert.False(SharedTypes.IsShared(typeof(FrozenNamespaceStruct*[][])));
    }

    [Fact]
    public void IsShared_WhenTypeDerivesFromAListedType_ReturnsTrue()
    {
        Assert.True(SharedTypes.IsShared(typeof(RecordingStream)));
    }

    // The listed types that are shared, and fixed. Every other listed type is shared, and its state can change.
    // A type added to SharedTypes must be put on one side: this test fails until it is.
    private static readonly Type[] s_listedTypesThatAreFixed =
    [
        typeof(string),
        typeof(Delegate),
        typeof(Type),
        typeof(MemberInfo),
        typeof(Assembly),
        typeof(Module),
        typeof(Pointer),
        typeof(Regex),
    ];

    [Fact]
    public void DescribeChangingShare_ForEveryListedType_IsNullForTheFixedOnesOnly()
    {
        Type named = typeof(System.Threading.Lock);
        Assert.Equal(SharedTypes.LockFullName, named.FullName);
        Type[] listed = [.. SharedTypes.Listed, .. SharedTypes.ListedGenerics, named];

        Assert.All(
            listed,
            type =>
                Assert.Equal(s_listedTypesThatAreFixed.Contains(type), SharedTypes.DescribeChangingShare(type) is null)
        );
        Assert.All(s_listedTypesThatAreFixed, type => Assert.Contains(type, listed));
        Assert.All(SharedTypes.ListedWithChangingState, type => Assert.Contains(type, SharedTypes.Listed));
    }

    [WindowsFact]
    public void DescribeChangingShare_WhenTypeIsAComImport_ReturnsAComObject()
    {
        Assert.Equal("a COM object", SharedTypes.DescribeChangingShare(typeof(ImportedComClass)));
    }

    // The comparer a HashSet<string> stores is an internal CoreLib type, distinct from what its Comparer property returns.
    private static object StoredStringSetComparer()
    {
        return typeof(HashSet<string>)
            .GetField("_comparer", BindingFlags.NonPublic | BindingFlags.Instance)!
#pragma warning disable MA0002 // The row is about the comparer a HashSet<string> picks when given none.
            .GetValue(new HashSet<string>())!;
#pragma warning restore MA0002
    }

    private static unsafe object NullIntPointer()
    {
        return Pointer.Box(null, typeof(int*));
    }

    private sealed class Elem(int value)
    {
        public int Value { get; } = value;
    }

    private sealed class RecordingStream : MemoryStream;

    // A comparer outside CoreLib: the comparer category covers only the comparers of the base class library.
    private sealed class UserStringComparer : IComparer<string>
    {
        public int Compare(string? x, string? y) => string.CompareOrdinal(x, y);
    }

#if !NET9_0_OR_GREATER
    // System.Threading.Lock is sealed from .NET 9 (CS0509), so a derived class exists only against the net8.0 stand-in.
    private sealed class DerivedLock : System.Threading.Lock;
#endif

    private sealed class InvalidCriticalHandle : CriticalHandleZeroOrMinusOneIsInvalid
    {
        protected override bool ReleaseHandle() => true;
    }

    [ComImport]
    [Guid("6B0F1C2E-6E0A-4F43-9E56-2D1B7A9C3F10")]
    private class ImportedComClass;
}
