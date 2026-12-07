using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using uContract.Exceptions;

namespace uContract.AotSmoke;

// ---- Fixtures that are NOT preserved. Never pass these to a reflection API in this program. ----

internal sealed class FlatType
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
}

internal sealed class FieldsOnlyType
{
    public int Value;
}

internal struct PointStruct
{
    public int X { get; set; }
    public int Y { get; set; }
}

internal sealed class StructHolder
{
    public PointStruct Location { get; set; }
}

internal sealed class LockHolder
{
    private readonly object _lock = new();

    public int Value { get; private set; }

    public void Touch()
    {
        lock (_lock)
        {
            Value++;
        }
    }
}

internal sealed class CustomerInfo
{
    public string Name { get; set; } = "";
}

internal sealed class OrderHolder
{
    public CustomerInfo Customer { get; set; } = new();
}

internal sealed record AddressRecord(string Street);

// Has no members at all. As T of EnsureAssignable it is "not visible" under Native AOT.
internal sealed class Marker;

internal struct ListHolder
{
    public List<int> Items;
}

internal sealed class Runner
{
    public int Runs { get; private set; }

    public void Run()
    {
        Runs++;
    }
}

internal sealed class AddressHolder
{
    public AddressRecord Address { get; set; } = new("");
}

internal sealed class LineElement
{
    public string Sku { get; set; } = "";
}

internal sealed class LinesHolder
{
    public List<LineElement> Items { get; set; } = [];
}

// ---- Members the library must preserve for the top-level type itself (no DynamicDependency). ----

internal sealed class PrivateFieldOnly(int secret)
{
    private readonly int _secret = secret;

    public bool Matches(int value) => _secret == value;
}

internal class InheritedPropertyBase
{
    public int Level { get; set; }
}

internal sealed class InheritedPropertyDerived : InheritedPropertyBase;

internal class ProtectedFieldBase(int secret)
{
    protected int Secret = secret;

    public bool Matches(int value) => Secret == value;
}

internal sealed class ProtectedFieldDerived(int secret) : ProtectedFieldBase(secret);

// ---- Fixtures that ARE preserved: only the nested type, via DynamicDependency. ----

internal sealed class PreservedInner
{
    public string Value { get; set; } = "";
}

internal sealed class PreservedOuter
{
    public PreservedInner Inner { get; set; } = new();
}

// ---- Old fixtures (issue #45). Each check that uses them names its mutation and its source of visibility. ----

// Visible as the T of Old only.
internal sealed class VaultCode(int code, string label)
{
    private readonly int _code = code;
    private readonly string _label = label;

    public string Describe() => $"code={_code}|label={_label}";
}

// Never the T of any call; only reached through the private field of an Old-only T.
internal sealed class TallyCounter
{
    public int Value;
}

// Visible as the T of Old only: its private reference field is rooted by Old's [DynamicallyAccessedMembers].
internal sealed class OldOnlyTally
{
    private readonly TallyCounter _counter = new() { Value = 1 };

    public int Count => _counter.Value;

    public void Bump() => _counter.Value++;
}

// Visible only as the T of an annotated generic forwarder of Old.
internal sealed class ForwardedTally
{
    private readonly TallyCounter _counter = new() { Value = 1 };

    public int Count => _counter.Value;

    public void Bump() => _counter.Value++;
}

// Old is called with T = SnapshotShape; the runtime type is SnapshotCircle, whose fields are not preserved.
internal class SnapshotShape
{
    public SnapshotShape Snapshot() => Contract.Old(() => this);
}

internal sealed class SnapshotCircle : SnapshotShape
{
    public int Radius;
}

// Hidden: never a T, never preserved. It may be a type argument of a T or of a member of a T (the element
// type of FrozenLeavesHolder.Leaves), or the element type of an array type that is a T.
internal sealed class HiddenLeaf
{
    public int Value;
}

// Hidden: never a T, never preserved; reached through a visible field of HiddenNestOuter.
internal sealed class HiddenNestInner
{
    public int Value;
    public HiddenLeaf Leaf = new();
}

internal sealed class HiddenNestOuter
{
    public HiddenNestInner Inner = new();
}

internal sealed class PreservedLeaf
{
    public int Value;
}

// Preserved with DynamicDependency(All) by its check.
internal sealed class PreservedNestInner
{
    public int Value;
    public PreservedLeaf Leaf = new();
}

internal sealed class PreservedNestOuter
{
    public PreservedNestInner Inner = new();
}

// Base-class auto-property: its backing field is private to the base and not preserved.
internal sealed record HiddenLine(string Sku);

internal class HiddenLinesBase
{
    public List<HiddenLine> Lines { get; set; } = [];
}

internal sealed class HiddenLinesDerived : HiddenLinesBase;

// The same shape on a separate hierarchy, preserved with DynamicDependency(All, typeof(PreservedLinesDerived)).
internal sealed record PreservedLine(string Sku);

internal class PreservedLinesBase
{
    public List<PreservedLine> Lines { get; set; } = [];
}

internal sealed class PreservedLinesDerived : PreservedLinesBase;

// SortedList<,> is used nowhere else: its definition is hidden.
internal sealed class ScoreBoard
{
    public SortedList<string, int> Scores = new(StringComparer.Ordinal) { ["a"] = 1 };
}

internal sealed class StockSheet
{
    public Dictionary<string, int> Stock { get; set; } = [];
}

internal sealed class PreservedStockSheet
{
    public Dictionary<string, int> Stock { get; set; } = [];
}

// Preserved with DynamicDependency(All) so that a change to it is reported, not "cannot compare".
internal sealed class CatalogItem
{
    public int Price;
}

internal sealed class Catalog
{
    public Dictionary<string, CatalogItem> Items = new(StringComparer.Ordinal);
}

// Preserved with DynamicDependency(All).
internal struct TagSet
{
    public List<string> Tags;
}

internal sealed class TagShelf
{
    public TagSet[] Sets = [];
}

// Preserved with DynamicDependency(All): a readonly field inside a struct field.
internal readonly struct ReadonlyTagBox(List<string> tags)
{
    public readonly List<string> Tags = tags;
}

internal struct OuterTagBox
{
    public ReadonlyTagBox Inner;
}

internal sealed class TagCabinet
{
    public OuterTagBox Box;
}

// Preserved with DynamicDependency(All), and Nullable<LabelSet> as well.
internal struct LabelSet
{
    public List<string> Labels;
}

internal sealed class LabelRack
{
    public LabelSet?[] Slots = [];
}

internal sealed class FinalizableFixture
{
    private static int s_finalized;

    public static int Finalized => Volatile.Read(ref s_finalized);

    public int Id;

#pragma warning disable MA0055 // The fixture must be finalizable: the check proves that Old's copies are never finalized.
    ~FinalizableFixture()
    {
        Interlocked.Increment(ref s_finalized);
    }
#pragma warning restore MA0055
}

internal sealed class PayloadHolder
{
    public object Payload = "";
}

internal sealed class Appointment
{
    public DateTime At { get; set; }
    public int Room { get; set; }
}

internal sealed class Greeter(string name)
{
    public string Greet() => "hi " + name;
}

internal sealed class GreetingHook
{
    public Func<string>? Hook { get; set; }
}

internal sealed class CompareHook
{
    public Func<int, int, int>? Hook { get; set; }
}

// The base auto-property's backing field is private to the base and not preserved.
internal class TaggedBase
{
    public ImmutableArray<string> Tags { get; set; } = [];
}

internal sealed class TaggedDerived : TaggedBase;

internal sealed class FrozenHolder
{
    public FrozenSet<string> Codes = Enumerable.Empty<string>().ToFrozenSet();
}

internal sealed class FrozenDictionaryHolder
{
    public FrozenDictionary<string, int> Counts = FrozenDictionary<string, int>.Empty;
}

// The elements are of a hidden type: under Native AOT they cannot be compared member by member.
internal sealed class FrozenLeavesHolder
{
    public FrozenSet<HiddenLeaf> Leaves = Enumerable.Empty<HiddenLeaf>().ToFrozenSet();
}

// The values are of a hidden type: under Native AOT they cannot be compared member by member.
internal sealed class LeafDictionaryHolder
{
    public Dictionary<string, HiddenLeaf> Leaves = new(StringComparer.Ordinal);
}

internal sealed class GridHolder
{
    public int[,] Cells = new int[0, 0];
}

internal sealed class FrozenSetListHolder
{
    public List<FrozenSet<string>> Sets = [];
}

internal sealed class FrozenSetEnumeratorHolder
{
    public FrozenSet<string>.Enumerator Position;
}

internal sealed unsafe class PointerHolder
{
    public int* Address;
}

// Implements IImmutableStack<int>. Its members throw: EnsureImmutableCollection reads the runtime type of
// its argument only.
internal sealed class PlateStack : IImmutableStack<int>
{
    public bool IsEmpty => throw new NotSupportedException();

    public IImmutableStack<int> Clear() => throw new NotSupportedException();

    public int Peek() => throw new NotSupportedException();

    public IImmutableStack<int> Pop() => throw new NotSupportedException();

    public IImmutableStack<int> Push(int value) => throw new NotSupportedException();

    public IEnumerator<int> GetEnumerator() => throw new NotSupportedException();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => throw new NotSupportedException();
}

// Hidden: never a T, never preserved. Reached through an interface-typed member.
internal interface IShippingLabel;

internal sealed record ShippingLabel(string Text) : IShippingLabel;

internal sealed class Parcel
{
    public IShippingLabel? Label { get; set; }
}

// The User class of docs/examples/USAGE_EXAMPLES.md (Field Assignment Validation), reduced to ChangeEmail
// and a ChangeEmailAndName that changes a member that is not assignable.
internal sealed class User(string email, string name)
{
    private string _email = email;
    private string _name = name;
    private DateTime _lastModified = DateTime.UtcNow;
    private readonly DateTime _createdAt = DateTime.UtcNow;

    // Neither changes in ChangeEmail; both are compared as public properties.
    public string Name => _name;

    public DateTime CreatedAt => _createdAt;

    public void ChangeEmail(string newEmail)
    {
        var oldState = Contract.Old(() => this);

        _email = newEmail;
        _lastModified = DateTime.UtcNow;

        Contract.EnsureAssignable(this, oldState, nameof(_email), nameof(_lastModified));
    }

    public void ChangeEmailAndName(string newEmail, string newName)
    {
        var oldState = Contract.Old(() => this);

        _email = newEmail;
        _name = newName;
        _lastModified = DateTime.UtcNow;

        Contract.EnsureAssignable(this, oldState, nameof(_email), nameof(_lastModified));
    }
}

internal sealed class RingNode
{
    public int Value;
    public RingNode? Next;
}

// Old shares an instance of this class with the original: it derives from CancellationTokenSource (issue #54).
internal sealed class CountingTokenSource : CancellationTokenSource
{
    public int Uses;

    public void Use()
    {
        var old = Contract.Old(() => this);
        Uses++;
        Contract.EnsureAssignable(this, old);
    }
}

// ---- Base-class members (issue #40). No DynamicDependency roots a fixture unless its comment says so. ----

// A public base property with a private getter: the derived type shows the setter only.
internal class PrivateGetterBase
{
    public string Secret { private get; set; } = "";
}

internal sealed class PrivateGetterDerived : PrivateGetterBase;

// A virtual property whose derived class overrides only the setter.
internal class SetterOnlyBase
{
    public virtual string S { get; set; } = "";
}

internal sealed class SetterOnlyOverride : SetterOnlyBase
{
    public override string S
    {
        set => base.S = value;
    }
}

// A three-level chain: the getter-only and the setter-only overrides declare no accessor in common.
internal class ChainBase
{
    public virtual string P { get; set; } = "";
}

internal class ChainGetterOverride : ChainBase
{
    public override string P => base.P;
}

internal sealed class ChainSetterOverride : ChainGetterOverride
{
    public override string P
    {
        set => base.P = value;
    }
}

// The base's private field is not preserved: nothing roots this hierarchy.
internal class HiddenCounterBase(int count)
{
    private readonly int _count = count;

    public bool Matches(int value) => _count == value;
}

internal sealed class HiddenCounterDerived(int count) : HiddenCounterBase(count)
{
    public int Level { get; set; }
}

// Preserved with DynamicDependency(NonPublicFields, typeof(KeptCounterBase)) by its checks: the base's private
// fields, _count and the backing field of P, are visible. The derived type overrides P with a getter and a
// setter, so it has an own member and a backing field of its own.
internal class KeptCounterBase(int count)
{
    private readonly int _count = count;

    public virtual int P { get; set; }

    public bool Matches(int value) => _count == value;
}

internal sealed class KeptCounterDerived(int count) : KeptCounterBase(count)
{
    public override int P { get; set; }
}

// Derives from a framework class (Collection<int>, System.Private.CoreLib), whose only instance field is
// private (Exception would not do: its _message is internal, so GetFields on a derived type lists it anyway).
// Preserved with DynamicDependency(NonPublicFields) on it and on Collection<int> by its check, so the private
// field of Collection<int> is visible; the walk up the base classes stops at Collection<int> all the same.
internal sealed class CodedCollection : Collection<int>
{
    public int Code;
}

// ---- Runtime types other than T (issue #40). Nothing preserves a fixture unless its comment says so. ----

internal sealed class UnseenTicket
{
    public int Seat { get; set; }
}

// Preserved with DynamicDependency(All, typeof(SeenTicket)) by its checks.
internal sealed class SeenTicket
{
    public int Seat { get; set; }
}

// The T of the checks below; its own members are preserved by the annotation on T.
internal class TicketBase
{
    public int Number { get; set; }
}

internal sealed class UnseenDerivedTicket : TicketBase
{
    public string Holder { get; set; } = "";
}

// Preserved with DynamicDependency(All, typeof(SeenDerivedTicket)) by its check.
internal sealed class SeenDerivedTicket : TicketBase
{
    public string Holder { get; set; } = "";
}

internal sealed class UnseenStatelessTicket : TicketBase;

// Preserved with DynamicDependency(All, typeof(SeenStatelessTicket)) by its check.
internal sealed class SeenStatelessTicket : TicketBase;

internal sealed class GenericTicket<TValue> : TicketBase
{
    public TValue? Value { get; set; }
}

// Preserved as the closed KeptGenericTicket<int> with DynamicDependency(All) by its check.
internal sealed class KeptGenericTicket<TValue> : TicketBase
{
    public TValue? Value { get; set; }
}

internal sealed class UnseenDrawingRandom(int seed) : Random(seed)
{
    public int Draws { get; set; }
}

internal sealed class UnseenPlainRandom(int seed) : Random(seed);

// Preserved with DynamicDependency(All, typeof(SeenPlainRandom)) by its check.
internal sealed class SeenPlainRandom(int seed) : Random(seed);

// Passed as T by one check, which preserves its members for every check; held by object in the others.
internal sealed class TicketPassedAsT
{
    public int Seat { get; set; }
}

// Preserved with DynamicDependency(All, typeof(VisibleParent)) by its check; the class derived from it is not, so
// it shows only the members it inherits.
internal class VisibleParent
{
    public int Level { get; set; }
}

internal sealed class InheritingChild : VisibleParent;

internal sealed class ParentHolder
{
    public VisibleParent Part { get; set; } = new();
}

// Nothing preserves UnseenOrder; its check preserves the nested enum alone, with
// DynamicDependency(PublicFields, typeof(UnseenOrder.State)).
internal sealed class UnseenOrder : TicketBase
{
    public enum State
    {
        Open,
        Closed,
    }

    public State Status { get; set; }
}

// Nothing preserves UnseenOuter.Inner.
internal sealed class UnseenOuter
{
    public int Level { get; set; }

    internal sealed class Inner
    {
        public int Depth { get; set; }
    }
}

// Passed as T; Items holds a yield iterator of this program, which nothing preserves.
internal sealed class NumbersHolder
{
    public IEnumerable<int> Items { get; set; } = [];
}

// Passed as T; Items holds a collection expression, a class the compiler builds in this program, which nothing
// preserves.
internal sealed class ReadOnlyNumbersHolder
{
    public IReadOnlyList<int> Items { get; set; } = [];
}

// Passed as T. Marked as a source generator marks its classes, with a name C# can write; it is its own enumerator,
// over a private array, and has state of its own.
[CompilerGenerated]
internal sealed class GeneratedTaggedCursor : IEnumerable<int>, IEnumerator<int>
{
    private readonly int[] _items = [1, 2];
    private int _index = -1;

    public string Tag = "";

    int IEnumerator<int>.Current => _items[_index];

    object System.Collections.IEnumerator.Current => _items[_index];

    public IEnumerator<int> GetEnumerator()
    {
        _index = -1;
        return this;
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    public bool MoveNext() => ++_index < _items.Length;

    public void Reset() => _index = -1;

    public void Dispose() { }
}

// Passed as T. Marked as a source generator marks its classes, implements only IEnumerable<int> over a private list,
// and has state of its own.
[CompilerGenerated]
internal sealed class GeneratedTaggedBag : IEnumerable<int>
{
    private readonly List<int> _items = [1, 2];

    public string Tag = "";

    public IEnumerator<int> GetEnumerator() => _items.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

// ---- Byref-like properties (issue #40). Nothing preserves a fixture unless its comment says so. ----

// Passed as T. Its ReadOnlySpan<byte> property shows the private array behind it.
internal sealed class SpanBytes(params byte[] bytes)
{
    private readonly byte[] _bytes = bytes;

    public ReadOnlySpan<byte> Bytes => _bytes;

    public void Overwrite(int index, byte value)
    {
        _bytes[index] = value;
    }
}

// Passed as T. Has no field; its only member is a ReadOnlySpan<byte> property.
internal sealed class EmptySpanSource
{
    [SuppressMessage(
        "Performance",
        "CA1822:Mark members as static",
        Justification = "An instance property is what EnsureAssignable lists."
    )]
    public ReadOnlySpan<byte> Bytes => [];
}

// Passed as T. Holds an Encoding, whose Preamble is a ReadOnlySpan<byte>.
internal sealed class EncodingHolder
{
    public System.Text.Encoding Encoding { get; set; } = System.Text.Encoding.UTF8;
}

// Reached as a member of SpanStateHolder. Only its public properties are preserved, by a generic method whose type
// parameter is annotated with PublicProperties: its ReadOnlySpan<byte> property is listed, the array behind it not.
internal sealed class PropertiesOnlySpanState(params byte[] bytes)
{
    private byte[] _bytes = bytes;

    public ReadOnlySpan<byte> Bytes => _bytes;

    public void Replace(params byte[] bytes)
    {
        _bytes = bytes;
    }
}

// Passed as T.
internal sealed class SpanStateHolder
{
    public PropertiesOnlySpanState State { get; set; } = new();
}

// A ref struct of this program: a byref-like type that is neither Span<T> nor ReadOnlySpan<T>.
internal readonly ref struct WindowView
{
    public int Start { get; init; }
}

// Passed as T. Its WindowView property shows the private field behind it.
internal sealed class SlidingWindow(int start)
{
    private int _start = start;

    public WindowView Current => new() { Start = _start };

    public void Move(int start)
    {
        _start = start;
    }
}

// ---- Inline arrays (issue #84). Nothing preserves a fixture unless its comment says so. ----

// Preserved with DynamicDependency(All) by its check.
[InlineArray(3)]
internal struct KeptIntBuffer
{
    private int _element;
}

// Passed as T.
internal sealed class KeptIntBufferHolder
{
    public KeptIntBuffer Buffer;
}

// Preserved with DynamicDependency(All) by its checks.
[InlineArray(3)]
internal struct KeptListBuffer
{
    private List<int> _element;
}

// Passed as T.
internal sealed class KeptListBufferHolder
{
    public KeptListBuffer Buffer;
}

// Preserved with DynamicDependency(All), with its element type, by its check.
internal struct KeptBadge
{
    public byte Tag;
    public string? Name;
}

// Preserved with DynamicDependency(All) by its check.
[InlineArray(3)]
internal struct KeptBadgeBuffer
{
    private KeptBadge _element;
}

// Passed as T.
internal sealed class KeptBadgeBufferHolder
{
    public KeptBadgeBuffer Buffer;
}

// Preserved with DynamicDependency(All) by its check. Equal by its hand-written Equals whatever its elements hold.
[InlineArray(3)]
internal struct KeptTolerantBuffer
{
    private int _element;

    public override readonly bool Equals(object? obj) => obj is KeptTolerantBuffer;

    public override readonly int GetHashCode() => 0;
}

// Passed as T.
internal sealed class KeptTolerantBufferHolder
{
    public KeptTolerantBuffer Buffer;
}

// Nothing preserves it: its element field is hidden from reflection.
[InlineArray(3)]
internal struct UnseenIntBuffer
{
    private int _element;
}

// Passed as T, of EnsureAssignable and of Old; that preserves its field, not the fields of UnseenIntBuffer.
internal sealed class UnseenIntBufferHolder
{
    public UnseenIntBuffer Buffer;
}

// Nothing preserves it; passed boxed, with T = object.
[InlineArray(3)]
internal struct UnseenBoxedBuffer
{
    private int _element;
}

// Nothing preserves it, so its fields are hidden; it has no hand-written Equals and holds a preserved inline array.
internal struct UnseenListBufferStruct
{
    public KeptListBuffer Buffer;
}

// Passed as T; that preserves its field, not the fields of UnseenListBufferStruct.
internal sealed class UnseenStructHolder
{
    public UnseenListBufferStruct Inner;
}

// Nothing preserves it, so its members are hidden; a record class, whose Equals is compiler-generated, holding a
// preserved inline array.
internal sealed record UnseenListBufferRecord
{
    public KeptListBuffer Buffer;
}

// Passed as T; that preserves its field, not the members of UnseenListBufferRecord.
internal sealed class UnseenRecordHolder
{
    public UnseenListBufferRecord Inner = new();
}

// Nothing preserves it; not an inline array. Equal by its hand-written Equals whatever its field holds.
internal struct UnseenTolerantPoint
{
    public int X;

    public override readonly bool Equals(object? obj) => obj is UnseenTolerantPoint;

    public override readonly int GetHashCode() => 0;
}

// Passed as T; that preserves its field, not the members of UnseenTolerantPoint.
internal sealed class UnseenTolerantPointHolder
{
    public UnseenTolerantPoint Inner;
}

// Nothing preserves it; not an inline array. Unequal by its hand-written Equals whatever its field holds.
internal struct UnseenStrictPoint
{
    public int X;

    public override readonly bool Equals(object? obj) => false;

    public override readonly int GetHashCode() => 0;
}

// Passed as T; that preserves its field, not the members of UnseenStrictPoint.
internal sealed class UnseenStrictPointHolder
{
    public UnseenStrictPoint Inner;
}

// Nothing preserves it: its element field is hidden. Equal by its hand-written Equals whatever its elements hold.
[InlineArray(3)]
internal struct UnseenTolerantBuffer
{
    private int _element;

    public override readonly bool Equals(object? obj) => obj is UnseenTolerantBuffer;

    public override readonly int GetHashCode() => 0;
}

// Passed as T; that preserves its field, not the fields of UnseenTolerantBuffer.
internal sealed class UnseenTolerantBufferHolder
{
    public UnseenTolerantBuffer Buffer;
}

// Nothing preserves it: its element field is hidden. Unequal by its hand-written Equals whatever its elements hold.
[InlineArray(3)]
internal struct UnseenStrictBuffer
{
    private int _element;

    public override readonly bool Equals(object? obj) => false;

    public override readonly int GetHashCode() => 0;
}

// Passed as T; that preserves its field, not the fields of UnseenStrictBuffer.
internal sealed class UnseenStrictBufferHolder
{
    public UnseenStrictBuffer Buffer;
}

internal sealed record Expect(
    Type? ExceptionType,
    string[] Substrings,
    bool ExpectDefault,
    string? ExpectedValue = null
)
{
    // The message of the NotSupportedException that the .NET 10 runtime throws for the built-in Equals of an inline array.
    // It sits here, not in Program, because a new member of Program renumbers the compiler-generated iterator names
    // (d__N) that other output lines print.
    public const string InlineArrayEqualsText =
        "Calling built-in Equals() or GetHashCode() on type marked as InlineArray is invalid";

    public static Expect Ok { get; } = new(null, [], false);

    public static Expect DefaultValue { get; } = new(null, [], true);

    // Passes when the result, rendered as a string, equals expected (ordinal); a null or default result renders as "default".
    public static Expect Value(string expected) => new(null, [], false, expected);

    public static Expect Throws<TException>(params string[] substrings)
        where TException : Exception => new(typeof(TException), substrings, false);
}

// A known failure of the postconditions-enabled expectation: the tracked issue, the target frameworks it applies to,
// and the exact exception type and message substring that identify it.
internal sealed record KnownIssue(string Issue, string[] Frameworks, Type ExceptionType, string Substring)
{
    // The target framework this binary was built for; a KnownIssue applies only to the frameworks it names.
#if NET10_0
    private const string BuiltFor = "net10.0";
#elif NET8_0
    private const string BuiltFor = "net8.0";
#else
#error Name the target framework of this build for KnownIssue.
#endif

    public bool AppliesToThisBuild => Frameworks.Contains(BuiltFor, StringComparer.Ordinal);
}

internal sealed record Check(
    int Id,
    string Name,
    Func<object?> Run,
    Expect Enabled,
    Expect Disabled,
    KnownIssue? Known = null
);

public static class Program
{
    private const string NestedTypeName = "uContract.AotSmoke.CustomerInfo";
    private const string LineTypeName = "uContract.AotSmoke.LineElement";
    private const string PreservedLineTypeName = "uContract.AotSmoke.PreservedLine";

    // Only the "cannot compare" message of an inline array whose element field is hidden says this.
    private const string HiddenElementFieldText =
        "it is an inline array whose element field is not visible to reflection";

    // The clause of that message for struct elements, which preserving the type does not let .NET 8 read.
    private const string HiddenElementFieldStructsText =
        "(if its elements are structs, the .NET 8 runtime still cannot read them without dynamic code)";
    private const string ElementsEntry = "(the elements; assignable patterns do not apply to them)";

    private static readonly string[] s_frozenCodes = ["a", "b"];
    private static readonly string[] s_otherFrozenCodes = ["a", "c"];
    private static readonly int[] s_numbers = [1, 2];
    private static readonly int[] s_otherNumbers = [1, 3];

    public static int Main(string[] args)
    {
        Console.WriteLine(RuntimeInformation.FrameworkDescription);

        // --assert refuses to fall back to report mode, so a publish that stopped being Native AOT fails the run.
        bool assert = args.Contains("--assert", StringComparer.Ordinal);
        if (assert && RuntimeFeature.IsDynamicCodeSupported)
        {
            Console.WriteLine("FAIL 0 Assert mode expected=Native AOT got=dynamic code supported");
            Console.WriteLine("SUMMARY PASS=0 XFAIL=0 FAIL=1");
            return 1;
        }

        bool report =
            !assert && (RuntimeFeature.IsDynamicCodeSupported || args.Contains("--report", StringComparer.Ordinal));
        bool postconditionsEnabled = new ContractConfiguration().PostconditionsEnabled;
        int passed = 0;
        int expectedFailures = 0;
        int failures = 0;
        int informational = 0;

        foreach (Check check in BuildChecks())
        {
            Expect expect = postconditionsEnabled ? check.Enabled : check.Disabled;
            KnownIssue? known = postconditionsEnabled && check.Known?.AppliesToThisBuild == true ? check.Known : null;
            (string status, string expected, string got, string message) = Evaluate(check, expect, report, known);
            Console.WriteLine($"{status} {check.Id} {check.Name} expected={expected} got={got} {message}");
            switch (status)
            {
                case "PASS":
                    passed++;
                    break;
                case "XFAIL":
                    expectedFailures++;
                    break;
                case "INFO":
                    informational++;
                    break;
                default:
                    failures++;
                    break;
            }
        }

        Console.WriteLine(
            $"SUMMARY PASS={passed} XFAIL={expectedFailures} FAIL={failures}" + (report ? $" INFO={informational}" : "")
        );
        return failures == 0 ? 0 : 1;
    }

    private static (string Status, string Expected, string Got, string Message) Evaluate(
        Check check,
        Expect expect,
        bool report,
        KnownIssue? known
    )
    {
        object? value = null;
        Exception? thrown = null;
        try
        {
            value = check.Run();
        }
        catch (Exception ex)
        {
            thrown = ex;
        }

        string expected;
        string got;
        bool pass;
        if (expect.ExceptionType is not null)
        {
            expected = expect.ExceptionType.Name;
            got = thrown?.GetType().Name ?? "no exception";
            string text = thrown?.Message ?? "";
            string? missing = expect.Substrings.FirstOrDefault(s => !text.Contains(s, StringComparison.Ordinal));
            pass = thrown?.GetType() == expect.ExceptionType && missing is null;
            if (thrown is not null && missing is not null)
            {
                got += $" missing '{missing}'";
            }
        }
        else
        {
            bool isDefault = value is null || (value is int number && number == 0);
            string rendered = isDefault ? "default" : value?.ToString() ?? "default";
            expected =
                expect.ExpectedValue is not null ? $"value {expect.ExpectedValue}"
                : expect.ExpectDefault ? "default value"
                : "no exception";
            got =
                thrown is not null ? thrown.GetType().Name
                : expect.ExpectedValue is not null ? $"value {rendered}"
                : expect.ExpectDefault ? (isDefault ? "default value" : $"value {value}")
                : "no exception";

            pass =
                thrown is null
                && (
                    expect.ExpectedValue is not null
                        ? string.Equals(rendered, expect.ExpectedValue, StringComparison.Ordinal)
                        : !expect.ExpectDefault || isDefault
                );
        }

        bool matchesKnown =
            known is not null
            && thrown?.GetType() == known.ExceptionType
            && thrown.Message.Contains(known.Substring, StringComparison.Ordinal);
        string status =
            report ? "INFO"
            : matchesKnown ? "XFAIL"
            : known is not null && pass ? "XPASS"
            : pass ? "PASS"
            : "FAIL";
        string message = FirstLine(thrown?.Message);
        if (known is not null && !string.Equals(status, "FAIL", StringComparison.Ordinal))
        {
            message += $" ({known.Issue})";
        }

        return (status, expected, got, message);
    }

    private static string FirstLine(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return "";
        }

        int newline = message.IndexOf('\n', StringComparison.Ordinal);
        return (newline < 0 ? message : message[..newline]).TrimEnd('\r');
    }

    private static string[] NestedText(string typeName, string path, string member) =>
        [typeName, path, $"'{member}' as assignable", "DynamicDependency", "DBC_POST=off"];

    private static object? NoResult(Action action)
    {
        action();
        return null;
    }

    private static IEnumerable<Check> BuildChecks()
    {
        Expect customerThrows = Expect.Throws<InvalidOperationException>(
            NestedText(NestedTypeName, "OrderHolder.Customer", "Customer")
        );
        Expect post = Expect.Throws<PostconditionViolationException>();

        yield return new Check(
            1,
            "Require false",
            static () => NoResult(static () => Contract.Require("smoke", static () => false)),
            Expect.Throws<PreconditionViolationException>(),
            Expect.Throws<PreconditionViolationException>()
        );
        // Old int: no mutation; visibility: T (int).
        yield return new Check(
            2,
            "Old int",
            static () => Contract.Old(static () => 42),
            Expect.Value("42"),
            Expect.Value("default")
        );

        // Old list: no mutation; visibility: T (List<string>), which makes List<> visible to every check.
        yield return new Check(3, "Old list", OldList, Expect.Value("a|sameInstance=False"), Expect.Value("default"));
        yield return new Check(
            4,
            "Flat unchanged",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new FlatType { Name = "a", Count = 1 },
                        new FlatType { Name = "a", Count = 1 }
                    )
                ),
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            5,
            "Flat property changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new FlatType { Name = "b", Count = 1 },
                        new FlatType { Name = "a", Count = 1 }
                    )
                ),
            post,
            Expect.Ok
        );
        yield return new Check(
            6,
            "Flat property changed assignable",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new FlatType { Name = "b", Count = 1 },
                        new FlatType { Name = "a", Count = 1 },
                        "Name"
                    )
                ),
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            7,
            "Fields-only field changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(new FieldsOnlyType { Value = 2 }, new FieldsOnlyType { Value = 1 })
                ),
            post,
            Expect.Ok
        );
        yield return new Check(
            8,
            "Struct member changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new StructHolder
                        {
                            Location = new PointStruct { X = 2, Y = 2 },
                        },
                        new StructHolder
                        {
                            Location = new PointStruct { X = 1, Y = 2 },
                        }
                    )
                ),
            post,
            Expect.Ok
        );
        yield return new Check(
            9,
            "Private lock unchanged",
            static () =>
                NoResult(static () =>
                {
                    LockHolder actual = new();
                    LockHolder expected = new();
                    actual.Touch();
                    expected.Touch();
                    Contract.EnsureAssignable(actual, expected);
                }),
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            10,
            "Nested class unchanged",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new OrderHolder { Customer = new CustomerInfo { Name = "a" } },
                        new OrderHolder { Customer = new CustomerInfo { Name = "a" } }
                    )
                ),
            customerThrows,
            Expect.Ok
        );
        yield return new Check(
            11,
            "Nested class value changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new OrderHolder { Customer = new CustomerInfo { Name = "b" } },
                        new OrderHolder { Customer = new CustomerInfo { Name = "a" } }
                    )
                ),
            customerThrows,
            Expect.Ok
        );
        yield return new Check(
            12,
            "Nested class member assignable",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new OrderHolder { Customer = new CustomerInfo { Name = "b" } },
                        new OrderHolder { Customer = new CustomerInfo { Name = "a" } },
                        "Customer"
                    )
                ),
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            13,
            "Nested record unchanged",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new AddressHolder { Address = new AddressRecord("x") },
                        new AddressHolder { Address = new AddressRecord("x") }
                    )
                ),
            // R8: AddressRecord has no visible members, and its Equals says the two records are equal.
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            14,
            "List of elements",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new LinesHolder { Items = [new LineElement { Sku = "s" }] },
                        new LinesHolder { Items = [new LineElement { Sku = "s" }] }
                    )
                ),
            Expect.Throws<InvalidOperationException>(NestedText(LineTypeName, "LinesHolder.Items[]", "Items")),
            Expect.Ok
        );
        yield return new Check(15, "Preserved nested value changed", PreservedChanged, post, Expect.Ok);
        yield return new Check(16, "Preserved nested unchanged", PreservedUnchanged, Expect.Ok, Expect.Ok);
        yield return new Check(
            17,
            "Immutable collection",
            static () => Contract.EnsureImmutableCollection(ImmutableList.Create("a", "b")),
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            18,
            "Mutable collection",
            static () => Contract.EnsureImmutableCollection(new List<string> { "a" }),
            post,
            Expect.Ok
        );
        yield return new Check(
            19,
            "Private field only changed",
            static () =>
                NoResult(static () => Contract.EnsureAssignable(new PrivateFieldOnly(2), new PrivateFieldOnly(1))),
            post,
            Expect.Ok
        );
        yield return new Check(
            20,
            "Inherited property changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new InheritedPropertyDerived { Level = 2 },
                        new InheritedPropertyDerived { Level = 1 }
                    )
                ),
            post,
            Expect.Ok
        );
        yield return new Check(
            21,
            "Inherited protected field changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(new ProtectedFieldDerived(2), new ProtectedFieldDerived(1))
                ),
            post,
            Expect.Ok
        );

        // ---- Old and EnsureAssignable under Native AOT (issue #45, spec section 5). ----
        // Each check names its mutation and its source of visibility. "Off" is the DBC_POST=off column: Old
        // returns default there, and EnsureAssignable returns without comparing and without checking its
        // compared values, so a check that passes Old's result to EnsureAssignable does nothing (issue #47).
        Expect offDefault = Expect.Value("default");

        // Mutation: none. Visibility: T. Private fields of T keep their values.
        yield return new Check(
            22,
            "Old private-field type",
            static () => Contract.Old(static () => new VaultCode(7, "x"))?.Describe(),
            Expect.Value("code=7|label=x"),
            offDefault
        );

        // Mutation: field write in the object a private field of T refers to. Visibility: T only, through
        // Old's [DynamicallyAccessedMembers]: the private field is visited, so the counter is copied.
        yield return new Check(
            23,
            "Old-only T private reference",
            OldOnlyPrivateReference,
            Expect.Value("copy=1|original=2"),
            offDefault
        );

        // The same through a generic forwarder annotated with Old's [DynamicallyAccessedMembers].
        yield return new Check(
            24,
            "Annotated forwarder private reference",
            ForwardedPrivateReference,
            Expect.Value("copy=1|original=2"),
            offDefault
        );

        // Mutation: none. Visibility: T = SnapshotShape (a base-class method calls Old(() => this)); the
        // runtime type SnapshotCircle is kept and its field keeps its value bitwise.
        yield return new Check(
            25,
            "Base-method runtime type",
            BaseMethodRuntimeType,
            Expect.Value("derived=True|radius=5"),
            offDefault
        );

        // Mutation: field writes on the nested object and on the object it refers to. Visibility: T's field
        // Inner only; HiddenNestInner's fields are hidden, so its copy keeps Value bitwise and shares Leaf.
        yield return new Check(
            26,
            "Nested unpreserved class",
            NestedUnpreserved,
            Expect.Value("inner=3|leaf=9"),
            offDefault
        );

        // The same with the nested type preserved by DynamicDependency(All): Leaf is copied too.
        yield return new Check(
            27,
            "Nested preserved class",
            NestedPreserved,
            Expect.Value("inner=3|leaf=4"),
            offDefault
        );

        // Mutation: indexer set on a List held by a base-class auto-property. Visibility: none for the
        // base's private backing field, so the copy shares the List: the change passes silently.
        yield return new Check(
            28,
            "Base auto-property hidden list indexer set",
            HiddenBaseListIndexerSet,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: Add. Visibility: DynamicDependency(All, typeof(PreservedLinesDerived)) covers the base's
        // backing field, and List<> is visible (check 3): the copy has its own List, so the count shows it.
        yield return new Check(29, "Preserved base auto-property list Add", PreservedBaseListAdd, post, Expect.Ok);

        // Mutation: indexer set. The List is copied, but its PreservedLine elements have no visible members
        // and their Equals says unequal: the comparison reports that it cannot compare them.
        yield return new Check(
            30,
            "Preserved base auto-property list indexer set",
            PreservedBaseListIndexerSet,
            Expect.Throws<InvalidOperationException>(
                NestedText(PreservedLineTypeName, "PreservedLinesDerived.Lines[]", "Lines")
            ),
            Expect.Ok
        );

        // Mutation: indexer set. Visibility: none for SortedList<,>: the copy shares its arrays, so the
        // change passes silently.
        yield return new Check(31, "Hidden SortedList indexer set", HiddenSortedListIndexerSet, Expect.Ok, Expect.Ok);

        // Mutation: Add beyond the copy's count. The copy's stale count shows it.
        yield return new Check(32, "Hidden SortedList Add", HiddenSortedListAdd, post, Expect.Ok);

        // Mutation: none (two separate graphs). Entries are compared through IDictionaryEnumerator (R7).
        yield return new Check(
            33,
            "Nested Dictionary unchanged",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new StockSheet { Stock = new(StringComparer.Ordinal) { ["a"] = 1 } },
                        new StockSheet { Stock = new(StringComparer.Ordinal) { ["a"] = 1 } }
                    )
                ),
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: a different value for the same key.
        yield return new Check(
            34,
            "Nested Dictionary value changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new StockSheet { Stock = new(StringComparer.Ordinal) { ["a"] = 2 } },
                        new StockSheet { Stock = new(StringComparer.Ordinal) { ["a"] = 1 } }
                    )
                ),
            post,
            Expect.Ok
        );

#if !HIDDEN_DICTIONARY_ENTRY // -p:AotSmokeHiddenDictionaryEntry=true builds the variant in which Dictionary<,>.Entry is hidden.
        // Mutation: none. Visibility: DynamicDependency(All) on Dictionary<string, int>; entries are still
        // compared through IDictionaryEnumerator (R7), so no KeyValuePair fields are needed.
        yield return new Check(
            35,
            "Preserved Dictionary unchanged",
            PreservedDictionaryUnchanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: field write on a dictionary value. Visibility: DynamicDependency(All) on
        // Dictionary<string, CatalogItem> makes Dictionary<,>.Entry visible, so the values are copied.
        yield return new Check(
            36,
            "Dictionary value field write, Entry visible",
            CatalogValueChangedEntryVisible,
            post,
            Expect.Ok
        );
#else
        // The same with Dictionary<,>.Entry hidden (this build preserves no Dictionary): the copy shares
        // the values, so the change passes silently.
        yield return new Check(
            36,
            "Dictionary value field write, Entry hidden",
            CatalogValueChangedEntryHidden,
            Expect.Ok,
            Expect.Ok
        );
#endif

        // Mutation: Add on a List inside a struct array element (Array.GetValue/SetValue). Visibility:
        // DynamicDependency(All) on TagSet.
        yield return new Check(37, "Struct array element List Add", StructArrayListAdd, post, Expect.Ok);

        // Mutation: Add on a List in a readonly field of a struct nested in a struct field. Visibility:
        // DynamicDependency(All) on both structs.
        yield return new Check(
            38,
            "Nested readonly struct field",
            NestedReadonlyStructField,
            Expect.Value("copy=a"),
            offDefault
        );

        // Mutation: Add on a List inside a Nullable<LabelSet>[] element (Array.GetValue/SetValue on a
        // Nullable array). Visibility: DynamicDependency(All) on LabelSet and on LabelSet?.
        yield return new Check(
            39,
            "Nullable struct array element",
            NullableStructArray,
            Expect.Value("copy=null|a"),
            offDefault
        );

        // Mutation: none; the copy is dropped and collected. Visibility: T. The queue stays empty.
        yield return new Check(
            40,
            "Finalizable copy not finalized",
            FinalizableCopyNotFinalized,
            Expect.Value("finalized=0"),
            Expect.Value("finalized=0")
        );

        // Mutation: none. Visibility: T. A string in an object field is shared, not copied.
        yield return new Check(
            41,
            "String in object field same",
            static () =>
            {
                PayloadHolder original = new() { Payload = new string('p', 3) };
                PayloadHolder? copy = Contract.Old(() => original);
                return copy is null ? null : $"same={ReferenceEquals(copy.Payload, original.Payload)}";
            },
            Expect.Value("same=True"),
            offDefault
        );

        // Mutation: a different DateTime (hidden fields). R3: Equals decides; no visible field makes it unequal.
        yield return new Check(
            42,
            "R3 DateTime changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new Appointment { At = new DateTime(2026, 10, 8, 0, 0, 0, DateTimeKind.Utc), Room = 1 },
                        new Appointment { At = new DateTime(2026, 10, 7, 0, 0, 0, DateTimeKind.Utc), Room = 1 }
                    )
                ),
            post,
            Expect.Ok
        );

        // Mutation: a different int.
        yield return new Check(
            43,
            "R3 int changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new Appointment { At = new DateTime(2026, 10, 7, 0, 0, 0, DateTimeKind.Utc), Room = 2 },
                        new Appointment { At = new DateTime(2026, 10, 7, 0, 0, 0, DateTimeKind.Utc), Room = 1 }
                    )
                ),
            post,
            Expect.Ok
        );

        // Mutation: the delegate's target replaced by another instance. R4: same method, different target.
        yield return new Check(
            44,
            "R4 same method different target",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new GreetingHook { Hook = new Greeter("a").Greet },
                        new GreetingHook { Hook = new Greeter("b").Greet }
                    )
                ),
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: the delegate replaced by an equal one (same target, same CoreLib-internal override,
        // ComparisonComparer<int>.Compare). Visibility: none; Native AOT still reads Method for this delegate,
        // and Delegate.Equals decides first. The null-Method / NotSupportedException branch is not reachable
        // with this fixture under Native AOT; unit tests cover it.
        yield return new Check(
            45,
            "Delegate Equals fast path (CoreLib override, Method readable)",
            DelegateEqualsFastPath,
            Expect.Value("method=readable|ensure=passed"),
            Expect.Value("method=readable|ensure=passed")
        );

        // Mutation: the target replaced by another instance of the same CoreLib-internal type (R4: same
        // method, different target). Visibility: none; Native AOT reads Method, so the methods are compared.
        // The null-Method / NotSupportedException branch is not reachable with this fixture under Native AOT;
        // unit tests cover it.
        yield return new Check(
            46,
            "Delegate same method, different target (CoreLib override)",
            DelegateSameMethodDifferentTarget,
            Expect.Value("method=readable|ensure=passed"),
            Expect.Value("method=readable|ensure=passed")
        );

        // Mutation: none. Visibility: none for the base's ImmutableArray backing field (bitwise, shared);
        // the inherited public property is visible through T.
        yield return new Check(
            47,
            "Hidden ImmutableArray backing field unchanged",
            HiddenImmutableArrayUnchanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: field write through the property setter (different content).
        yield return new Check(
            48,
            "Hidden ImmutableArray backing field replaced",
            HiddenImmutableArrayReplaced,
            post,
            Expect.Ok
        );

        // Mutation: none. Visibility: T. A System.Collections.Frozen set is shared by Old (namespace rule).
        yield return new Check(
            49,
            "Frozen set shared by Old",
            FrozenSharedByOld,
            Expect.Value("same=True"),
            offDefault
        );

        // Mutation: none (two frozen sets of equal content). A FrozenSet<T> is compared element by element,
        // in enumeration order: different instances with equal elements are equal.
        yield return new Check(
            50,
            "Frozen set compared by elements",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new FrozenHolder { Codes = s_frozenCodes.ToFrozenSet(StringComparer.Ordinal) },
                        new FrozenHolder { Codes = s_frozenCodes.ToFrozenSet(StringComparer.Ordinal) }
                    )
                ),
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: none. Visibility: T; FieldInfo.GetValue boxes the pointer field as a Pointer.
        yield return new Check(51, "Pointer field unchanged", PointerUnchanged, Expect.Ok, Expect.Ok);

        // Mutation: field write (another address).
        yield return new Check(52, "Pointer field changed", PointerChanged, post, Expect.Ok);

        // Mutation: none (two equal records). R8: the interface member holds a hidden record whose Equals
        // says equal.
        yield return new Check(
            53,
            "R8 interface member equal hidden record",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new Parcel { Label = new ShippingLabel("x") },
                        new Parcel { Label = new ShippingLabel("x") }
                    )
                ),
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: field writes on assignable members only. Visibility: T (User) for Old and EnsureAssignable.
        yield return new Check(
            54,
            "User.ChangeEmail pairing",
            static () => NoResult(static () => new User("ada@example.com", "Ada").ChangeEmail("ada@byron.example")),
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: field write on _name, which is not assignable.
        yield return new Check(
            55,
            "User.ChangeEmailAndName pairing",
            static () =>
                NoResult(static () =>
                    new User("ada@example.com", "Ada").ChangeEmailAndName("ada@byron.example", "Ada Byron")
                ),
            post,
            Expect.Ok
        );

        // Mutation: none. Visibility: T (RingNode). A cycle is copied and compared.
        yield return new Check(56, "Cyclic pairing unchanged", CyclicUnchanged, Expect.Ok, Expect.Ok);

        // Mutation: field write on the second node of the cycle.
        yield return new Check(57, "Cyclic pairing changed", CyclicChanged, post, Expect.Ok);

        // ---- EnsureAssignable and its arguments (issues #47 and #52). Each check returns "none", "violation",
        // or the ParamName of an ArgumentNullException. FlatType is already the T of checks 4 to 6. ----

        // A null compared value is compared as a value: one null is a violation. With DBC_POST=off the
        // method returns without comparing.
        yield return new Check(
            58,
            "EnsureAssignable null expected",
            static () =>
                CallOutcomeOf(static () => Contract.EnsureAssignable(new FlatType { Name = "a", Count = 1 }, null!)),
            Expect.Value("violation"),
            Expect.Value("none")
        );
        yield return new Check(
            59,
            "EnsureAssignable null actual",
            static () =>
                CallOutcomeOf(static () => Contract.EnsureAssignable(null!, new FlatType { Name = "a", Count = 1 })),
            Expect.Value("violation"),
            Expect.Value("none")
        );

        // The pattern array is checked in every call. Passes before and after issue #47: a pin.
        yield return new Check(
            60,
            "EnsureAssignable null patterns",
            static () =>
                CallOutcomeOf(static () =>
                    Contract.EnsureAssignable(
                        new FlatType { Name = "a", Count = 1 },
                        new FlatType { Name = "a", Count = 1 },
                        null!
                    )
                ),
            Expect.Value("assignableFieldPatterns"),
            Expect.Value("assignableFieldPatterns")
        );

        // With a null compared value too, the exception names the pattern array in every call.
        yield return new Check(
            61,
            "EnsureAssignable null expected and patterns",
            static () =>
                CallOutcomeOf(static () =>
                    Contract.EnsureAssignable(new FlatType { Name = "a", Count = 1 }, null!, null!)
                ),
            Expect.Value("assignableFieldPatterns"),
            Expect.Value("assignableFieldPatterns")
        );

        // The pairing in a call made while another contract check is running: Old returns default there,
        // with postconditions on or off. "skipped" would mean that the condition of Require did not run:
        // preconditions are off in the environment, or an earlier check left the recursion guard set.
        // "guard-cleared" would mean that the pairing cleared the recursion guard that Require had set.
        yield return new Check(
            62,
            "User.ChangeEmail pairing inside Require",
            GuardedUserPairing,
            Expect.Value("ran"),
            Expect.Value("ran")
        );

        // Two nulls are equal.
        yield return new Check(
            63,
            "EnsureAssignable both null",
            static () => CallOutcomeOf(static () => Contract.EnsureAssignable<FlatType>(null!, null!)),
            Expect.Value("none"),
            Expect.Value("none")
        );

        // EnsureImmutableCollection checks its collection for null only when it checks the collection.
        yield return new Check(
            64,
            "EnsureImmutableCollection null collection",
            static () => CallOutcomeOf(static () => Contract.EnsureImmutableCollection<ImmutableList<string>>(null!)),
            Expect.Value("collection"),
            Expect.Value("none")
        );

        // ---- T is a string, a delegate type or a nullable value type: the two values are compared as a
        // whole, without the members of T (issue #52). ----
        yield return new Check(
            65,
            "EnsureAssignable strings that differ",
            static () => CallOutcomeOf(static () => Contract.EnsureAssignable("abc", "abd")),
            Expect.Value("violation"),
            Expect.Value("none")
        );
        yield return new Check(
            66,
            "EnsureAssignable equal int?",
            static () => CallOutcomeOf(static () => Contract.EnsureAssignable<int?>(1, 1)),
            Expect.Value("none"),
            Expect.Value("none")
        );
        yield return new Check(
            67,
            "EnsureAssignable different DateTime?",
            static () =>
                CallOutcomeOf(static () =>
                    Contract.EnsureAssignable<DateTime?>(
                        new DateTime(2026, 10, 8, 0, 0, 0, DateTimeKind.Utc),
                        new DateTime(2026, 10, 9, 0, 0, 0, DateTimeKind.Utc)
                    )
                ),
            Expect.Value("violation"),
            Expect.Value("none")
        );
        yield return new Check(
            68,
            "EnsureAssignable equal DateTime?",
            static () =>
                CallOutcomeOf(static () =>
                    Contract.EnsureAssignable<DateTime?>(
                        new DateTime(2026, 10, 8, 0, 0, 0, DateTimeKind.Utc),
                        new DateTime(2026, 10, 8, 0, 0, 0, DateTimeKind.Utc)
                    )
                ),
            Expect.Value("none"),
            Expect.Value("none")
        );

        // "same-instance" would mean that the two delegates are one reference and the check proves nothing.
        yield return new Check(
            69,
            "EnsureAssignable delegates for one method",
            SameMethodDelegates,
            Expect.Value("none"),
            Expect.Value("none")
        );

        // Checks 70 and 72 record what Native AOT does with a nullable struct that holds a reference. No
        // attribute preserves ListHolder, and the annotation on T names the fields of Nullable<ListHolder>
        // only. Measured: its field is visible to reflection in this program all the same, so the results are
        // those of the JIT. If it were hidden, Equals would say "unequal" for two lists with equal content
        // (check 70: "violation"), and Old could not copy what it cannot see (check 72: "none").
        yield return new Check(
            70,
            "EnsureAssignable ListHolder? with equal lists",
            NullableStructsWithEqualLists,
            Expect.Value("none"),
            Expect.Value("none")
        );

        // The null rule comes before the rule "no members visible": Marker has none, and two Markers that
        // are not null throw InvalidOperationException under Native AOT.
        yield return new Check(
            71,
            "EnsureAssignable one null, T without members",
            static () => CallOutcomeOf(static () => Contract.EnsureAssignable(new Marker(), null!)),
            Expect.Value("violation"),
            Expect.Value("none")
        );
        yield return new Check(
            72,
            "Old and EnsureAssignable on a ListHolder? changed in place",
            NullableStructChangedInPlace,
            Expect.Value("violation"),
            Expect.Value("none")
        );

        // ---- One instance of a type that Old shares, and its state can change, passed as actual and as
        // expected: nothing is compared and the call says so (issue #54). ----
        Expect sameSharedInstance = Expect.Throws<InvalidOperationException>(
            "uContract.AotSmoke.CountingTokenSource",
            "the same instance",
            "System.Threading.CancellationTokenSource",
            "DBC_POST=off"
        );
        yield return new Check(
            73,
            "Old and EnsureAssignable on this in a class derived from CancellationTokenSource",
            SharedInstanceComparedWithOld,
            sameSharedInstance,
            Expect.Ok
        );

        // IDisposable declares no property, so under Native AOT T has no visible members: this case is
        // reported first.
        yield return new Check(
            74,
            "EnsureAssignable<IDisposable> one CancellationTokenSource-derived instance",
            SharedInstanceThroughAnInterface,
            sameSharedInstance,
            Expect.Ok
        );

        // ---- A FrozenSet<T> or a FrozenDictionary<TKey, TValue> that a member holds is compared element by
        // element, in enumeration order, and one passed as T is compared as a whole in the same way
        // (issue #49). ----

        // Mutation: one element replaced (two frozen sets of different content). Visibility: T.
        yield return new Check(
            75,
            "Frozen sets of different content",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new FrozenHolder { Codes = s_frozenCodes.ToFrozenSet(StringComparer.Ordinal) },
                        new FrozenHolder { Codes = s_otherFrozenCodes.ToFrozenSet(StringComparer.Ordinal) }
                    )
                ),
            post,
            Expect.Ok
        );

        // Mutation: none (two frozen dictionaries of equal content). Visibility: T.
        yield return new Check(
            76,
            "Frozen dictionary compared by entries",
            FrozenDictionariesOfEqualContent,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: one element replaced (two frozen sets of different content). T is the FrozenSet<T> itself:
        // the two sets are compared as a whole, and the violation says so.
        yield return new Check(
            77,
            "EnsureAssignable<FrozenSet<string>> sets of different content",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        s_frozenCodes.ToFrozenSet(StringComparer.Ordinal),
                        s_otherFrozenCodes.ToFrozenSet(StringComparer.Ordinal)
                    )
                ),
            Expect.Throws<PostconditionViolationException>("is compared as a whole"),
            Expect.Ok
        );

        // Mutation: none (two frozen sets, each with its own element of equal Value). Visibility: T; none for
        // HiddenLeaf under Native AOT, where its Equals says unequal: the comparison reports that it cannot
        // compare the elements. Under the JIT the members of HiddenLeaf are visible and the elements are equal.
        yield return new Check(
            78,
            "Frozen set of elements with hidden members",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new FrozenLeavesHolder { Leaves = new[] { new HiddenLeaf { Value = 1 } }.ToFrozenSet() },
                        new FrozenLeavesHolder { Leaves = new[] { new HiddenLeaf { Value = 1 } }.ToFrozenSet() }
                    )
                ),
            Expect.Throws<InvalidOperationException>("cannot compare", "uContract.AotSmoke.HiddenLeaf"),
            Expect.Ok
        );

        // The same two sets, with the FrozenSet<T> itself as T: the sets are compared as a whole, so the path
        // to the elements that cannot be compared starts at the set and names no member. Under the JIT the
        // members of HiddenLeaf are visible and the elements are equal.
        yield return new Check(
            79,
            "EnsureAssignable<FrozenSet<HiddenLeaf>> elements with hidden members",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new[] { new HiddenLeaf { Value = 1 } }.ToFrozenSet(),
                        new[] { new HiddenLeaf { Value = 1 } }.ToFrozenSet()
                    )
                ),
            Expect.Throws<InvalidOperationException>(
                "cannot compare",
                "uContract.AotSmoke.HiddenLeaf",
                "reached through 'FrozenSet`1[]'"
            ),
            Expect.Ok
        );

        // ---- Two arrays are equal only when they have the same rank, and the same length and lower bound in
        // every dimension (issue #57). ----

        // Mutation: the lengths per dimension differ (a 1x2 and a 2x1 array of the same elements in order).
        // Visibility: T.
        yield return new Check(
            80,
            "Arrays of the same elements and different lengths per dimension",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new GridHolder
                        {
                            Cells = new[,]
                            {
                                { 1, 2 },
                            },
                        },
                        new GridHolder
                        {
                            Cells = new[,]
                            {
                                { 1 },
                                { 2 },
                            },
                        }
                    )
                ),
            post,
            Expect.Ok
        );

        // ---- An array type or System.Array as T is compared as a whole (issue #57). ----

        // Mutation: one element differs. T is the array type itself: the two arrays are compared element by
        // element, and the violation says that they are compared as a whole.
        yield return new Check(
            81,
            "EnsureAssignable<int[]> arrays with one element differing",
            static () => NoResult(static () => Contract.EnsureAssignable(s_numbers, s_otherNumbers)),
            Expect.Throws<PostconditionViolationException>("is compared as a whole"),
            Expect.Ok
        );

        // Mutation: none (two arrays, each with its own element of equal Value). Visibility: none for
        // HiddenLeaf under Native AOT, where its Equals says unequal: the comparison reports that it cannot
        // compare the elements, and the path to them starts at the parameter. Under the JIT the members of
        // HiddenLeaf are visible and the elements are equal.
        yield return new Check(
            82,
            "EnsureAssignable<HiddenLeaf[]> elements with hidden members",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable<HiddenLeaf[]>(
                        [new HiddenLeaf { Value = 1 }],
                        [new HiddenLeaf { Value = 1 }]
                    )
                ),
            Expect.Throws<InvalidOperationException>(
                "cannot compare",
                "uContract.AotSmoke.HiddenLeaf",
                "reached through 'actual[]'"
            ),
            Expect.Ok
        );

        // ---- Old copies an array whose element type is declared in System.Collections.Frozen, and a value
        // type declared in System.Collections.Frozen (issue #57). ----

        // Mutation: an element of the list is replaced through the indexer by a set of different content.
        // Visibility: DynamicDependency(All) on List<FrozenSet<string>>. The list keeps its elements in an
        // array of frozen sets: Old copies that array, so the copy still holds the first set.
        yield return new Check(
            83,
            "List of frozen sets with one element replaced",
            FrozenSetListElementReplaced,
            post,
            Expect.Ok
        );

        // Mutation: none. The enumerator of a FrozenSet<T> is a value type declared in
        // System.Collections.Frozen: it is copied and compared like any other value type.
        yield return new Check(
            84,
            "Enumerator of a frozen set unchanged",
            FrozenSetEnumeratorUnchanged,
            Expect.Ok,
            Expect.Ok
        );

        // ---- EnsureImmutableCollection reports an array as mutable, whatever its element type. ----

        // An array whose element type is an immutable collection: the check passes it to the method; with
        // postconditions on it expects the violation, and with postconditions off it expects no exception. An array
        // is reported as mutable whatever its element type.
        yield return new Check(
            85,
            "EnsureImmutableCollection array of immutable lists",
            static () => NoResult(static () => Contract.EnsureImmutableCollection(new[] { ImmutableList.Create(1) })),
            post,
            Expect.Ok
        );

        // An array of function pointers: on .NET 8, under the JIT, reading the interfaces of its type throws
        // ArgumentException and reading its namespace throws BadImageFormatException, so this case is part of the
        // program. The check passes such an array to the method; with postconditions on it expects the violation,
        // and with postconditions off it expects no exception.
        yield return new Check(
            86,
            "EnsureImmutableCollection array of function pointers",
            FunctionPointerArrayEnsured,
            post,
            Expect.Ok
        );

        // ---- EnsureImmutableCollection accepts a frozen set. ----

        // A FrozenSet<T> passes.
        yield return new Check(
            87,
            "EnsureImmutableCollection frozen set of strings",
            static () =>
                NoResult(static () =>
                    Contract.EnsureImmutableCollection(s_frozenCodes.ToFrozenSet(StringComparer.Ordinal))
                ),
            Expect.Ok,
            Expect.Ok
        );

        // ---- EnsureImmutableCollection decides by the immutable interfaces, not by the namespace. ----

        // A builder is declared in System.Collections.Immutable and implements none of IImmutableList<T>,
        // IImmutableSet<T>, IImmutableDictionary<TKey, TValue>, IImmutableStack<T> and IImmutableQueue<T>.
        yield return new Check(
            88,
            "EnsureImmutableCollection builder of an immutable list",
            static () => NoResult(static () => Contract.EnsureImmutableCollection(ImmutableList.CreateBuilder<int>())),
            post,
            Expect.Ok
        );

        // A class of this program that implements IImmutableStack<int>, passed as its own type: the method
        // reads the interfaces of its runtime type. The justification of the trimming suppression on the interface
        // read of Contract.EnsureImmutableCollection relies on this check: whoever edits or removes it should
        // read that justification first.
        yield return new Check(
            89,
            "EnsureImmutableCollection class that implements IImmutableStack",
            static () => NoResult(static () => Contract.EnsureImmutableCollection(new PlateStack())),
            Expect.Ok,
            Expect.Ok,
            new KnownIssue(
                "#85",
                ["net10.0"],
                typeof(PostconditionViolationException),
                "resultingCollection is an immutable collection"
            )
        );

        // ---- EnsureImmutableCollection accepts a read-only wrapper. ----

        // A ReadOnlyCollection<T> is a view of the list that it wraps, and it passes although that list can change.
        yield return new Check(
            90,
            "EnsureImmutableCollection read-only collection over a list",
            static () => NoResult(static () => Contract.EnsureImmutableCollection(new ReadOnlyCollection<int>([1]))),
            Expect.Ok,
            Expect.Ok
        );

        // ---- EnsureImmutableCollection accepts a type by the full name of its generic type definition. ----

        // The subject has the full name System.Collections.ObjectModel.ReadOnlySet`1: on net8.0 a class of this
        // program (see ReadOnlySetStandIn.cs), on net10.0 the framework type. In both cases the library refers to
        // it only by its full name, so the check shows that the method accepts a type by the full name of its
        // generic type definition. The other checks of this method that expect no exception with postconditions on
        // pass a type that is, derives from or implements a type that the library refers to.
        yield return new Check(
            91,
            "EnsureImmutableCollection class with the full name of ReadOnlySet",
#if NET9_0_OR_GREATER
            static () =>
                NoResult(static () => Contract.EnsureImmutableCollection(new ReadOnlySet<int>(new HashSet<int>()))),
#else
            static () => NoResult(static () => Contract.EnsureImmutableCollection(new ReadOnlySet<int>())),
#endif
            Expect.Ok,
            Expect.Ok
        );

        // ---- Two dictionaries of different counts are different before any entry is read (issue #50). ----

        // Mutation: Add (two separate graphs; the common key holds two HiddenLeaf instances of equal Value).
        // Visibility: T; none for HiddenLeaf under Native AOT, where its Equals says unequal: comparing the
        // common entry would report that it cannot compare the values. The counts differ, so no entry is read.
        yield return new Check(
            92,
            "Dictionaries of different counts with hidden values",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(
                        new LeafDictionaryHolder
                        {
                            Leaves = new(StringComparer.Ordinal)
                            {
                                ["a"] = new HiddenLeaf { Value = 1 },
                                ["b"] = new HiddenLeaf { Value = 2 },
                            },
                        },
                        new LeafDictionaryHolder
                        {
                            Leaves = new(StringComparer.Ordinal) { ["a"] = new HiddenLeaf { Value = 1 } },
                        }
                    )
                ),
            post,
            Expect.Ok
        );

        // ---- Base-class members and inherited getters (issue #40). Each check returns "none" or the violation
        // entries, separated by '|', because Expect.Throws matches substrings only. ----
        Expect offNone = Expect.Value("none");

        // Mutation: the property setter. Visibility: T; the base's private getter is not visible through T and
        // is found on the base class, so the property is compared through it.
        yield return new Check(
            93,
            "Inherited property with a private getter changed",
            static () =>
                ViolationEntriesOf(static () =>
                    Contract.EnsureAssignable(
                        new PrivateGetterDerived { Secret = "b" },
                        new PrivateGetterDerived { Secret = "a" }
                    )
                ),
            Expect.Value("Secret"),
            offNone
        );

        // Mutation: the setter-only override. Visibility: T; Native AOT lists the override and its base
        // declaration, which are merged: the property is listed once and read through the base getter.
        yield return new Check(
            94,
            "Setter-only override changed",
            static () =>
                ViolationEntriesOf(static () =>
                    Contract.EnsureAssignable(new SetterOnlyOverride { S = "b" }, new SetterOnlyOverride { S = "a" })
                ),
            Expect.Value("S"),
            offNone
        );

        // Mutation: the setter-only override of a three-level chain. Visibility: T; the declarations of P are
        // merged, and P is read through the getter-only override.
        yield return new Check(
            95,
            "Setter-only override over a getter-only override changed",
            static () =>
                ViolationEntriesOf(static () =>
                    Contract.EnsureAssignable(new ChainSetterOverride { P = "b" }, new ChainSetterOverride { P = "a" })
                ),
            Expect.Value("P"),
            offNone
        );

        // Mutation: a private field of the base class (constructor argument). Visibility: T's own property only;
        // the base's private field is not preserved, so it is not compared and the change passes: the
        // documented limit.
        yield return new Check(
            96,
            "Hidden base private field changed",
            static () =>
                NoResult(static () =>
                    Contract.EnsureAssignable(new HiddenCounterDerived(2), new HiddenCounterDerived(1))
                ),
            Expect.Ok,
            Expect.Ok
        );

        // The way out: DynamicDependency(NonPublicFields, typeof(KeptCounterBase)) preserves the base's private
        // fields, so the change is reported.
        yield return new Check(
            97,
            "Preserved base private field changed",
            PreservedBasePrivateFieldChanged,
            Expect.Value("_count"),
            offNone
        );

        // Mutation: the override of P (its own backing field). The base's backing field of P is visible but left
        // out, because the compared P overrides the property it backs. The pattern names P and its backing field.
        yield return new Check(
            98,
            "Preserved base, overridden auto-property changed, assignable",
            PreservedBaseOverriddenPropertyAssignable,
            Expect.Ok,
            Expect.Ok
        );

        // The same without a pattern: P and the derived type's own backing field, which no other member's name
        // collides with, so it is not qualified.
        yield return new Check(
            99,
            "Preserved base, overridden auto-property changed",
            PreservedBaseOverriddenPropertyChanged,
            Expect.Value("P|<P>k__BackingField"),
            offNone
        );

        // Mutation: the element (held by the private field of Collection<int>; the count stays the same) and the
        // derived type's own field. Visibility: DynamicDependency(NonPublicFields) on CodedCollection and on
        // Collection<int>, so the private field of Collection<int> is visible to reflection (the second part of
        // the result names it); the walk stops at Collection<int>, a framework class by its public key token,
        // so that field is not an entry. A sequence built on a framework class is compared by its elements too,
        // which are reported in an entry of their own.
        yield return new Check(
            100,
            "Base-class walk stops at a framework class",
            FrameworkBaseClassWalkStops,
            Expect.Value("Code|(the elements; assignable patterns do not apply to them)|frameworkPrivateFields=items"),
            Expect.Value("none|frameworkPrivateFields=items")
        );

        // ---- Two arrays of one primitive or enum element type are compared in place, without boxing (issue #64). ----

        // Mutation: none (two byte[] of equal elements). Visibility: T (byte[]).
        yield return new Check(
            101,
            "EnsureAssignable<byte[]> arrays of equal elements",
            ByteArraysEqual,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: the last element. The violation says that the arrays are compared as a whole.
        yield return new Check(
            102,
            "EnsureAssignable<byte[]> arrays with one element differing",
            ByteArraysDiffer,
            Expect.Throws<PostconditionViolationException>("is compared as a whole"),
            Expect.Ok
        );

        // Mutation: none by float.Equals: NaN against NaN, and 0.0 against -0.0, whose bits differ.
        yield return new Check(
            103,
            "EnsureAssignable<float[]> arrays of NaN and of 0.0 against -0.0",
            FloatArraysEqualByEquals,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: none (two DayOfWeek[] of equal elements), then the last element.
        yield return new Check(
            104,
            "EnsureAssignable<DayOfWeek[]> arrays of equal elements",
            EnumArraysEqual,
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            105,
            "EnsureAssignable<DayOfWeek[]> arrays with one element differing",
            EnumArraysDiffer,
            Expect.Throws<PostconditionViolationException>("is compared as a whole"),
            Expect.Ok
        );

        // Mutation: none (two int[,] of the same shape and elements), then the last element. A multi-dimensional
        // array is read in place as well.
        yield return new Check(
            106,
            "EnsureAssignable<int[,]> arrays of equal elements",
            GridArraysEqual,
            Expect.Ok,
            Expect.Ok
        );
        yield return new Check(
            107,
            "EnsureAssignable<int[,]> arrays with one element differing",
            GridArraysDiffer,
            Expect.Throws<PostconditionViolationException>("is compared as a whole"),
            Expect.Ok
        );

        // Mutation: set accessor of an auto-property declared on T (a public member with its own backing field,
        // both visible through T). The anchored property name excuses the property and its backing field.
        yield return new Check(
            108,
            "Auto-property changed, assignable by its property name",
            AutoPropertyAssignableByPropertyName,
            Expect.Ok,
            Expect.Ok
        );

        // ---- A runtime type other than T that shows no declared member is not compared (issue #40). ----

        // Mutation: none. Visibility: nothing preserves UnseenTicket, so its members cannot be listed.
        yield return new Check(
            109,
            "EnsureAssignable<object> unpreserved class unchanged",
            UnseenTicketAsObject,
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.UnseenTicket",
                "(T is System.Object)",
                "[DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(uContract.AotSmoke.UnseenTicket))]"
            ),
            Expect.Ok
        );

        // Mutation: Seat. Visibility: DynamicDependency(All, typeof(SeenTicket)) on the method that runs.
        yield return new Check(
            110,
            "EnsureAssignable<object> preserved class changed",
            SeenTicketAsObjectChanged,
            Expect.Throws<PostconditionViolationException>("Seat"),
            Expect.Ok
        );

        // Mutation: none. Visibility: as check 110.
        yield return new Check(
            111,
            "EnsureAssignable<object> preserved class unchanged",
            SeenTicketAsObjectUnchanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: none. Visibility: T (TicketBase) only; the derived type's Holder is not preserved.
        yield return new Check(
            112,
            "EnsureAssignable<TicketBase> unpreserved derived type unchanged",
            UnseenDerivedTicketUnchanged,
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.UnseenDerivedTicket",
                "(T is uContract.AotSmoke.TicketBase)"
            ),
            Expect.Ok
        );

        // Mutation: Holder, declared on the derived type. Visibility: as check 112. It must not pass silently.
        yield return new Check(
            113,
            "EnsureAssignable<TicketBase> unpreserved derived type, derived member changed",
            UnseenDerivedTicketChanged,
            Expect.Throws<InvalidOperationException>("cannot compare uContract.AotSmoke.UnseenDerivedTicket"),
            Expect.Ok
        );

        // Mutation: Holder. Visibility: DynamicDependency(All, typeof(SeenDerivedTicket)) on the method that runs.
        yield return new Check(
            114,
            "EnsureAssignable<TicketBase> preserved derived type, derived member changed",
            SeenDerivedTicketChanged,
            Expect.Throws<PostconditionViolationException>("Holder"),
            Expect.Ok
        );

        // Mutation: none. Visibility: T (Random) only; the subclass's Draws is not preserved.
        yield return new Check(
            115,
            "EnsureAssignable<Random> unpreserved subclass that adds a field",
            UnseenDrawingRandomUnchanged,
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.UnseenDrawingRandom",
                "(T is System.Random)"
            ),
            Expect.Ok
        );

        // Mutation: none. Known false positive: the subclass adds nothing, but nothing preserves it.
        yield return new Check(
            116,
            "EnsureAssignable<Random> unpreserved subclass that adds nothing",
            UnseenPlainRandomUnchanged,
            Expect.Throws<InvalidOperationException>("cannot compare uContract.AotSmoke.UnseenPlainRandom"),
            Expect.Ok
        );

        // Mutation: another seed. Visibility: DynamicDependency(All, typeof(SeenPlainRandom)) on the method that
        // runs, and T (Random) preserves its own private field.
        yield return new Check(
            117,
            "EnsureAssignable<Random> preserved subclass, another seed",
            SeenPlainRandomOtherSeed,
            Expect.Throws<PostconditionViolationException>("_impl"),
            Expect.Ok
        );

        // Mutation: none. Known false positive: a stateless subclass that nothing preserves, passed as its base.
        yield return new Check(
            118,
            "EnsureAssignable<TicketBase> unpreserved stateless subclass",
            UnseenStatelessTicketUnchanged,
            Expect.Throws<InvalidOperationException>("cannot compare uContract.AotSmoke.UnseenStatelessTicket"),
            Expect.Ok
        );

        // Mutation: none. Visibility: DynamicDependency(All, typeof(SeenStatelessTicket)) on the method that runs.
        yield return new Check(
            119,
            "EnsureAssignable<TicketBase> preserved stateless subclass",
            SeenStatelessTicketUnchanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: none. Visibility: T (TicketBase) only; nothing preserves GenericTicket<int>.
        yield return new Check(
            120,
            "EnsureAssignable<TicketBase> unpreserved generic subclass",
            GenericTicketUnchanged,
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.GenericTicket`1[System.Int32]",
                "typeof(uContract.AotSmoke.GenericTicket<System.Int32>))]"
            ),
            Expect.Ok
        );

        // Mutation: none. Visibility: nothing preserves Queue<int> for reflection; a framework collection is no
        // exception. (Not List<int>: check 3 makes List<> visible to every check, so List<int> shows its members
        // here and is compared.)
        yield return new Check(
            121,
            "EnsureAssignable<object> Queue<int> unchanged",
            IntQueueAsObject,
            Expect.Throws<InvalidOperationException>(
                "cannot compare System.Collections.Generic.Queue`1[System.Int32]",
                "[DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(System.Collections.Generic.Queue<System.Int32>))]"
            ),
            Expect.Ok
        );

        // Mutation: Seat. Visibility: T (TicketPassedAsT), which preserves its members for every check.
        yield return new Check(
            122,
            "EnsureAssignable<TicketPassedAsT> changed",
            TicketPassedAsTChanged,
            Expect.Throws<PostconditionViolationException>("Seat"),
            Expect.Ok
        );

        // Mutation: none. Visibility: as check 122, though the values are held by object here.
        yield return new Check(
            123,
            "EnsureAssignable<object> type passed elsewhere as T, unchanged",
            TicketPassedAsTAsObjectUnchanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: Seat. Visibility: as check 123.
        yield return new Check(
            124,
            "EnsureAssignable<object> type passed elsewhere as T, changed",
            TicketPassedAsTAsObjectChanged,
            Expect.Throws<PostconditionViolationException>("Seat"),
            Expect.Ok
        );

        // Mutation: none (two different instances). Visibility: DynamicDependency(All, typeof(VisibleParent)) on
        // the method that runs; InheritingChild shows only the members it inherits.
        yield return new Check(
            125,
            "Nested unpreserved class that only inherits visible members",
            NestedInheritingChild,
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.InheritingChild",
                "reached through 'ParentHolder.Part'",
                "[DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(uContract.AotSmoke.InheritingChild))] on a method that runs"
            ),
            Expect.Ok
        );

        // ---- A value of a framework value type other than T: its Equals decides first (issue #40). ----

        // Mutation: none. Visibility: nothing preserves DateTime for reflection here; Equals says equal.
        yield return new Check(
            126,
            "EnsureAssignable<object> equal boxed DateTime",
            EqualDateTimesAsObject,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: none (a snapshot taken with Old). Visibility: as check 126, for decimal.
        yield return new Check(
            127,
            "EnsureAssignable<IComparable> unchanged decimal",
            UnchangedDecimalAsComparable,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: another tick. Visibility: as check 126; Equals says unequal, so the fields decide.
        yield return new Check(
            128,
            "EnsureAssignable<object> unequal boxed DateTime",
            UnequalDateTimesAsObject,
            Expect.Throws<PostconditionViolationException>(),
            Expect.Ok
        );

        // Mutation: another price. Visibility: as check 127; measured: decimal shows no declared member here, so
        // once its Equals says unequal its fields cannot be listed.
        yield return new Check(
            129,
            "EnsureAssignable<IComparable> changed decimal",
            ChangedDecimalAsComparable,
            Expect.Throws<InvalidOperationException>(
                "cannot compare System.Decimal",
                "(T is System.IComparable)",
                "typeof(System.Decimal))]"
            ),
            Expect.Ok
        );

        // ---- What counts as a declared member, iterators, and the C# name of a nested type (issue #40). ----

        // Mutation: none. Visibility: T (TicketBase), and DynamicDependency(All) on the nested enum UnseenOrder.State
        // only; a nested type is not a member of UnseenOrder, so UnseenOrder still shows none.
        yield return new Check(
            130,
            "EnsureAssignable<TicketBase> unpreserved class whose nested type is preserved",
            UnseenOrderWithPreservedState,
            Expect.Throws<InvalidOperationException>("cannot compare uContract.AotSmoke.UnseenOrder"),
            Expect.Ok
        );

        // Mutation: none (two iterators of one yield method). Visibility: T (NumbersHolder); nothing preserves the
        // iterator, which is enumerated, not read by its members.
        yield return new Check(
            131,
            "Nested yield iterators of equal elements",
            NestedIteratorsEqual,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: another last element. Visibility: as check 131.
        yield return new Check(
            132,
            "Nested yield iterators of different elements",
            NestedIteratorsDiffer,
            Expect.Throws<PostconditionViolationException>("Items"),
            Expect.Ok
        );

        // Mutation: none. Visibility: nothing preserves the iterator, which lists no member; T is IEnumerable<int>.
        // An iterator is compared by its elements, so neither the rule for a runtime type that shows no declared
        // member nor the older "no members visible" rule reports it.
        yield return new Check(
            133,
            "EnsureAssignable<IEnumerable<int>> yield iterators of equal elements",
            TopLevelIteratorsEqual,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: one more element (two iterators of one yield method, CountTo(3) against CountTo(2)). Visibility:
        // nothing preserves the iterator; T is IEnumerable<int>. The violation names the elements only: no member of
        // the iterator was listed, so the message does not say that members were listed from its runtime type.
        yield return new Check(
            137,
            "EnsureAssignable<IEnumerable<int>> yield iterators of different elements",
            TopLevelIteratorsDiffer,
            Expect.Value(ElementsEntry),
            Expect.Value("none")
        );

        // Mutation: none. Visibility: nothing preserves the iterator; List<int> shows its members (see check 3). The
        // two values are of different runtime types, compared by their elements.
        yield return new Check(
            138,
            "EnsureAssignable<IEnumerable<int>> yield iterator against List<int> of equal elements",
            IteratorAgainstListEqual,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: another last element. Visibility: as check 138.
        yield return new Check(
            139,
            "EnsureAssignable<IEnumerable<int>> yield iterator against List<int> of different elements",
            IteratorAgainstListDiffer,
            Expect.Throws<PostconditionViolationException>("They are sequences of different runtime types"),
            Expect.Ok
        );

        // Mutation: none. Visibility: nothing preserves UnseenOuter.Inner; the fix names it in C# syntax.
        yield return new Check(
            134,
            "EnsureAssignable<object> unpreserved nested class",
            UnseenInnerAsObject,
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.UnseenOuter+Inner",
                "typeof(uContract.AotSmoke.UnseenOuter.Inner))]"
            ),
            Expect.Ok
        );

        // Mutation: Value. Visibility: DynamicDependency(All, typeof(KeptGenericTicket<int>)) on the method that runs. (A
        // generic definition of its own: preserving one GenericTicket<> would make GenericTicket<int> of check 120
        // show its members too, measured.)
        yield return new Check(
            135,
            "EnsureAssignable<TicketBase> preserved closed generic subclass changed",
            PreservedGenericTicketChanged,
            Expect.Throws<PostconditionViolationException>("Value"),
            Expect.Ok
        );

        // Mutation: none. A LINQ query held by object is a sequence that is not a collection: the message says to
        // materialise it, not to preserve the query's internal type.
        yield return new Check(
            136,
            "EnsureAssignable<object> LINQ queries",
            LinqQueriesAsObject,
            Expect.Throws<InvalidOperationException>("is a sequence that is not a collection", "ToList()"),
            Expect.Ok
        );

        // ---- A collection expression, a class the compiler builds (issue #40). ----

        // Mutation: none (a snapshot taken with Old). Visibility: T (ReadOnlyNumbersHolder); nothing preserves the
        // class of the collection expression, which is enumerated, not read by its members.
        yield return new Check(
            140,
            "Nested collection expression unchanged",
            NestedCollectionExpressionUnchanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: one more element. Visibility: as check 140.
        yield return new Check(
            141,
            "Nested collection expression changed",
            NestedCollectionExpressionChanged,
            Expect.Throws<PostconditionViolationException>("Items"),
            Expect.Ok
        );

        // Mutation: none. Visibility: nothing preserves the class of the collection expression; T is
        // IReadOnlyList<int>.
        yield return new Check(
            142,
            "EnsureAssignable<IReadOnlyList<int>> collection expressions of equal elements",
            TopLevelCollectionExpressionsEqual,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: another last element. Visibility: as check 142. The violation names the elements only, as for
        // check 137.
        yield return new Check(
            143,
            "EnsureAssignable<IReadOnlyList<int>> collection expressions of different elements",
            TopLevelCollectionExpressionsDiffer,
            Expect.Value(ElementsEntry),
            Expect.Value("none")
        );

        // Mutation: none. Visibility: nothing preserves the enumerator of a yield method that returns only
        // IEnumerator<int>; T is IEnumerator<int>. It is compared by its fields, which it does not show, and the fix
        // names no typeof, which C# cannot write for it.
        yield return new Check(
            144,
            "EnsureAssignable<IEnumerator<int>> yield enumerators",
            TopLevelEnumerators,
            Expect.Throws<InvalidOperationException>(
                "The type is compiler-generated and cannot be named in typeof.",
                "return IEnumerable<T> from the yield method that builds it"
            ),
            Expect.Ok
        );

        // Mutation: Tag. Visibility: T (GeneratedTaggedBag). A [CompilerGenerated] class that implements only
        // IEnumerable (as a source generator emits) is a class of yours, compared by its members.
        yield return new Check(
            145,
            "EnsureAssignable<GeneratedTaggedBag> tag changed",
            GeneratedTaggedBagChanged,
            Expect.Value("Tag"),
            Expect.Value("none")
        );

        // Mutation: Extra. Visibility: T (FileBag). A file class (metadata name <Program>F…__FileBag) is a class of
        // yours, compared by its members and not enumerated (its enumerator throws).
        yield return new Check(
            146,
            "EnsureAssignable<FileBag> extra changed",
            FileBagChanged,
            Expect.Value("Extra"),
            Expect.Value("none")
        );

        // Mutation: Tag. Visibility: T (GeneratedTaggedCursor). A [CompilerGenerated] class with a name C# can write
        // that is its own enumerator (a source generator's cursor) is a class of yours, compared by its members.
        yield return new Check(
            147,
            "EnsureAssignable<GeneratedTaggedCursor> tag changed",
            GeneratedTaggedCursorChanged,
            Expect.Value("Tag"),
            Expect.Value("none")
        );

        // ---- The iterator of a local function that captures a variable (spec amendment 9). ----
        // The compiler nests it (<<UptoByLocalFunction>g__Impl|0>d) in a [CompilerGenerated] display class and does
        // not mark it itself; nothing preserves either. It is compared by its elements, as a yield iterator is.

        // Mutation: none. Visibility: T (NumbersHolder); nothing preserves the iterator; List<int> shows its members.
        yield return new Check(
            148,
            "Nested capturing local iterator against List<int> of equal elements",
            NestedCapturingIteratorAgainstListEqual,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: another last element. Visibility: as check 148.
        yield return new Check(
            149,
            "Nested capturing local iterator against List<int> of different elements",
            NestedCapturingIteratorAgainstListDiffer,
            Expect.Throws<PostconditionViolationException>("Items"),
            Expect.Ok
        );

        // Mutation: none. Visibility: nothing preserves the iterator; T is IEnumerable<int>. The value also records how
        // many instance fields reflection lists for the iterator.
        yield return new Check(
            150,
            "EnsureAssignable<IEnumerable<int>> capturing local iterator against List<int> of equal elements",
            CapturingIteratorAgainstListEqual,
            Expect.Value("fields=0|none"),
            Expect.Value("fields=0|none")
        );

        // Mutation: another last element. Visibility: as check 150; T is object.
        yield return new Check(
            151,
            "EnsureAssignable<object> capturing local iterator against List<int> of different elements",
            CapturingIteratorAgainstListDifferAsObject,
            Expect.Throws<PostconditionViolationException>("They are sequences of different runtime types"),
            Expect.Ok
        );

        // Mutation: none (the captured delegates differ, the elements are equal). Visibility: nothing preserves the
        // iterator; T is IEnumerable<int>. By its members the two would differ in their captured state.
        yield return new Check(
            152,
            "EnsureAssignable<IEnumerable<int>> capturing local iterators of different delegates and equal elements",
            CapturingIteratorsOfDifferentDelegatesEqual,
            Expect.Ok,
            Expect.Ok
        );

        // ---- Byref-like properties (issue #40). Reflection cannot read them; the fields behind them are compared. ----

        // Mutation: none. Visibility: T (SpanBytes); its ReadOnlySpan<byte> property is not compared.
        yield return new Check(153, "Span property unchanged", SpanPropertyUnchanged, Expect.Ok, Expect.Ok);

        // Mutation: element write in the array behind the span property. Visibility: as check 153.
        yield return new Check(
            154,
            "Span property changed",
            SpanPropertyChanged,
            Expect.Throws<PostconditionViolationException>("_bytes"),
            Expect.Ok
        );

        // Mutation: none (two instances). Visibility: T (EmptySpanSource), whose only member is a ReadOnlySpan<byte>
        // property; a byref-like property does not count as visible, so the rule "no members visible" applies.
        yield return new Check(
            155,
            "Span property as the only member, two instances",
            OnlySpanPropertyUnchanged,
            Expect.Throws<InvalidOperationException>(
                "are properties of a byref-like type",
                "do not count as members",
                "DBC_POST=off"
            ),
            Expect.Ok
        );

        // Mutation: none. Visibility: T (EncodingHolder); no DynamicDependency roots UTF8Encoding, whose Preamble is a
        // ReadOnlySpan<byte>.
        yield return new Check(156, "Encoding member unchanged", EncodingUnchanged, Expect.Ok, Expect.Ok);

        // Mutation: the Encoding member replaced by one with another preamble. Visibility: T (EncodingHolder); no
        // DynamicDependency roots UTF8Encoding. The value also records what reflection lists for UTF8Encoding.
        // Expected values measured, see #40 byref-like: UTF8Encoding shows no member, so it cannot be compared.
        yield return new Check(
            157,
            "Encoding member replaced",
            EncodingReplaced,
            Expect.Value("fields=0|properties=0|Preamble=False|cannot compare"),
            Expect.Value("fields=0|properties=0|Preamble=False|none")
        );

        // Mutation: the array behind the span property replaced. Visibility: T (SpanStateHolder); only the public
        // properties of PropertiesOnlySpanState are preserved. The value also records what reflection lists for it.
        // Expected values measured, see #40 byref-like: the span property is listed and the field is not; the span
        // property does not count as visible, so the type shows no members and cannot be compared.
        yield return new Check(
            158,
            "Properties-only span state changed",
            PropertiesOnlySpanStateChanged,
            Expect.Value("fields=0|properties=1|Bytes=True|cannot compare"),
            Expect.Value("fields=0|properties=1|Bytes=True|none")
        );

        // Mutation: none. Visibility: T (SlidingWindow), whose WindowView property is of a ref struct of this program.
        // Expected values measured, see #40 byref-like.
        yield return new Check(
            159,
            "Ref struct property unchanged",
            RefStructPropertyUnchanged,
            Expect.Value("none"),
            Expect.Value("none")
        );

        // Mutation: field write behind the ref struct property. Visibility: as check 159. Expected values measured,
        // see #40 byref-like.
        yield return new Check(
            160,
            "Ref struct property changed",
            RefStructPropertyChanged,
            Expect.Value("violation:_start"),
            Expect.Value("none")
        );

        // ---- Inline arrays (issue #84): compared element by element, or "cannot compare" where Native AOT cannot
        // read the elements. ----

        // Mutation: element 2 written. Visibility: DynamicDependency(All, typeof(KeptIntBuffer)) on the method that runs.
        yield return new Check(
            161,
            "Preserved int inline array, later element changed",
            KeptIntBufferLaterElementChanged,
            Expect.Throws<PostconditionViolationException>("Buffer"),
            Expect.Ok
        );

        // Mutation: none (distinct equal lists). Visibility: DynamicDependency(All, typeof(KeptListBuffer)).
        yield return new Check(
            162,
            "Preserved List<int> inline array, distinct equal lists",
            KeptListBufferEqualLists,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: element 2 written. Visibility: nothing preserves UnseenIntBuffer, so its element field is hidden.
        yield return new Check(
            163,
            "Unpreserved inline array field",
            UnseenIntBufferLaterElementChanged,
            Expect.Throws<InvalidOperationException>([
                .. NestedText("uContract.AotSmoke.UnseenIntBuffer", "UnseenIntBufferHolder.Buffer", "Buffer"),
                "[DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(uContract.AotSmoke.UnseenIntBuffer))]",
                HiddenElementFieldText,
                HiddenElementFieldStructsText,
            ]),
            Expect.Ok
        );

        // Mutation: none (two boxes of equal elements). Visibility: nothing preserves UnseenBoxedBuffer; T is object.
        yield return new Check(
            164,
            "EnsureAssignable<object> unpreserved inline array",
            UnseenBoxedBufferAsObject,
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.UnseenBoxedBuffer",
                "[DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(uContract.AotSmoke.UnseenBoxedBuffer))]",
                "DBC_POST=off",
                HiddenElementFieldText,
                HiddenElementFieldStructsText
            ),
            Expect.Ok
        );

        // Mutation: none. Visibility: DynamicDependency(All) on KeptBadgeBuffer and KeptBadge. The .NET 8 runtime
        // reads struct elements only with dynamic code. On net8.0 the call throws (README, inline arrays, case (2):
        // on the .NET 8 runtime without dynamic code an inline array of struct elements cannot be read); on net10.0
        // the runtime reads them and the call passes.
        yield return new Check(165, "Preserved inline array of struct elements", KeptBadgeBufferUnchanged,
#if NET10_0
            Expect.Ok,
#elif NET8_0
            Expect.Throws<InvalidOperationException>(
                "cannot compare uContract.AotSmoke.KeptBadgeBuffer",
                "dynamic code",
                "DBC_POST=off"
            ),
#else
#error Name the target framework of this build for check 165.
#endif
            Expect.Ok);

        // Mutation: Add on the list in element 2 of the original. Visibility: DynamicDependency(All,
        // typeof(KeptListBuffer)); Old copies every element.
        yield return new Check(
            166,
            "Old preserved List<int> inline array, element 2 changed in place",
            OldKeptListBufferElementChangedInPlace,
            Expect.Throws<PostconditionViolationException>("Buffer"),
            Expect.Ok
        );

        // Mutation: element 2 written. Visibility: DynamicDependency(All, typeof(KeptTolerantBuffer)); its
        // hand-written Equals says equal.
        yield return new Check(
            167,
            "Preserved inline array with a hand-written Equals, elements differ",
            KeptTolerantBufferElementChanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: none. Visibility: T (UnseenIntBufferHolder); nothing preserves UnseenIntBuffer. Old does not throw.
        yield return new Check(
            168,
            "Old unpreserved inline array field",
            OldUnseenIntBufferHolder,
            Expect.Value("copied"),
            Expect.Value("default")
        );

        // Mutation: element 2 replaced by a list with other elements; element 0 is one list shared by both sides.
        // Visibility: T (UnseenStructHolder) and DynamicDependency(All, typeof(KeptListBuffer)); nothing preserves
        // UnseenListBufferStruct, so its fields are hidden. Known limitation (spec revision 17): the struct shows no
        // field, so its built-in Equals decides, and that sees only element 0 of the inline array on .NET 8; the
        // difference in element 2 passes, where the JIT reports it (measured: passes). Ways out: preserve the struct
        // with [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(UnseenListBufferStruct))], or list
        // 'Inner' as assignable.
        yield return new Check(
            169,
            "Unpreserved struct without Equals holding a preserved inline array, later element changed",
            UnseenStructHoldingKeptListBufferLaterElementChanged,
#if NET10_0
            // ADR-0021, "Known limitation: a struct or a record class that nothing preserves": on the .NET 10 runtime
            // the built-in Equals throws NotSupportedException.
            Expect.Throws<NotSupportedException>(Expect.InlineArrayEqualsText),
#elif NET8_0
            Expect.Ok,
#else
#error Name the target framework of this build for check 169.
#endif
            Expect.Ok
        );

        // The hand-written Equals of a struct is found by resolving the Equals its box dispatches to; that runs for
        // every struct pair, also one with no inline array, and must not fail for a method nothing preserves.
        // Mutation: field X written. Visibility: T (UnseenTolerantPointHolder); nothing preserves UnseenTolerantPoint.
        yield return new Check(
            170,
            "Unpreserved struct with a hand-written Equals that says equal, field changed",
            UnseenTolerantPointChanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: field X written. Visibility: T (UnseenStrictPointHolder); nothing preserves UnseenStrictPoint.
        yield return new Check(
            171,
            "Unpreserved struct with a hand-written Equals that says unequal, field changed",
            UnseenStrictPointChanged,
            Expect.Throws<PostconditionViolationException>("Inner"),
            Expect.Ok
        );

        // Mutation: element 2 written. Visibility: T (UnseenTolerantBufferHolder); nothing preserves
        // UnseenTolerantBuffer, so its element field is hidden.
        yield return new Check(
            172,
            "Unpreserved inline array with a hand-written Equals that says equal, element changed",
            UnseenTolerantBufferChanged,
            Expect.Ok,
            Expect.Ok
        );

        // Mutation: none. Visibility: T (UnseenStrictBufferHolder); nothing preserves UnseenStrictBuffer.
        yield return new Check(
            173,
            "Unpreserved inline array with a hand-written Equals that says unequal",
            UnseenStrictBufferUnchanged,
            Expect.Throws<InvalidOperationException>([
                .. NestedText("uContract.AotSmoke.UnseenStrictBuffer", "UnseenStrictBufferHolder.Buffer", "Buffer"),
                HiddenElementFieldText,
            ]),
            Expect.Ok
        );

        // On net8.0, control for check 169: the same fixture with element 0 different and element 2 equal is
        // reported, so the built-in Equals that decides there sees element 0. Mutation: element 0 holds different
        // lists. Visibility: as check 169.
        yield return new Check(
            174,
            "Unpreserved struct without Equals holding a preserved inline array, element 0 changed",
            UnseenStructHoldingKeptListBufferFirstElementChanged,
#if NET10_0
            // ADR-0021, "Known limitation: a struct or a record class that nothing preserves": on the .NET 10 runtime
            // the built-in Equals throws NotSupportedException, so this check no longer controls check 169.
            Expect.Throws<NotSupportedException>(Expect.InlineArrayEqualsText),
#elif NET8_0
            Expect.Throws<PostconditionViolationException>("Inner"),
#else
#error Name the target framework of this build for check 174.
#endif
            Expect.Ok
        );

        // Check 168 followed by a compare of the original with its copy. Mutation: none. Visibility: as check 168.
        yield return new Check(
            175,
            "Old unpreserved inline array field, then compared",
            OldUnseenIntBufferHolderCompared,
            Expect.Throws<InvalidOperationException>([
                .. NestedText("uContract.AotSmoke.UnseenIntBuffer", "UnseenIntBufferHolder.Buffer", "Buffer"),
                HiddenElementFieldText,
            ]),
            Expect.Ok
        );

        // Mutation: element 2 replaced by a list with other elements; element 0 is one list shared by both sides.
        // Visibility: T (UnseenRecordHolder) and DynamicDependency(All, typeof(KeptListBuffer)); nothing preserves
        // UnseenListBufferRecord, so its members are hidden. Known limitation (spec revisions 17 and 22): a record
        // class whose members reflection does not show is decided by its compiler-generated Equals, which compares the
        // inline array with its built-in Equals, and that sees only element 0 on .NET 8; the difference in element 2
        // passes, where the JIT reports it. Ways out: preserve the record with
        // [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(UnseenListBufferRecord))], or list 'Inner' as
        // assignable.
        yield return new Check(
            176,
            "Unpreserved record class holding a preserved inline array, later element changed",
            UnseenRecordHoldingKeptListBufferLaterElementChanged,
#if NET10_0
            // ADR-0021, "Known limitation: a struct or a record class that nothing preserves": on the .NET 10 runtime
            // the built-in Equals throws NotSupportedException.
            Expect.Throws<NotSupportedException>(Expect.InlineArrayEqualsText),
#elif NET8_0
            Expect.Ok,
#else
#error Name the target framework of this build for check 176.
#endif
            Expect.Ok
        );

        // On net8.0, control for check 176: with element 0 different, the record's Equals says "unequal", and its
        // members cannot be listed, so the call cannot compare it; this shows that the record's Equals decides there.
        // Mutation: element 0 holds different lists. Visibility: as check 176.
        yield return new Check(
            177,
            "Unpreserved record class holding a preserved inline array, element 0 changed",
            UnseenRecordHoldingKeptListBufferFirstElementChanged,
#if NET10_0
            // ADR-0021, "Known limitation: a struct or a record class that nothing preserves": on the .NET 10 runtime
            // the built-in Equals throws NotSupportedException, so this check no longer controls check 176.
            Expect.Throws<NotSupportedException>(Expect.InlineArrayEqualsText),
#elif NET8_0
            Expect.Throws<InvalidOperationException>(
                "EnsureAssignable cannot compare uContract.AotSmoke.UnseenListBufferRecord",
                "UnseenRecordHolder.Inner"
            ),
#else
#error Name the target framework of this build for check 177.
#endif
            Expect.Ok
        );
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptListBuffer))]
    private static object? UnseenRecordHoldingKeptListBufferFirstElementChanged()
    {
        UnseenRecordHolder actual = new();
        UnseenRecordHolder expected = new();
        actual.Inner.Buffer[0] = [9];
        expected.Inner.Buffer[0] = [2];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptListBuffer))]
    private static object? UnseenRecordHoldingKeptListBufferLaterElementChanged()
    {
        List<int> shared = [0];
        UnseenRecordHolder actual = new();
        UnseenRecordHolder expected = new();
        actual.Inner.Buffer[0] = shared;
        expected.Inner.Buffer[0] = shared;
        actual.Inner.Buffer[2] = [9];
        expected.Inner.Buffer[2] = [2];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenTolerantPointChanged()
    {
        UnseenTolerantPointHolder actual = new() { Inner = new UnseenTolerantPoint { X = 1 } };
        UnseenTolerantPointHolder expected = new() { Inner = new UnseenTolerantPoint { X = 2 } };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenStrictPointChanged()
    {
        UnseenStrictPointHolder actual = new() { Inner = new UnseenStrictPoint { X = 1 } };
        UnseenStrictPointHolder expected = new() { Inner = new UnseenStrictPoint { X = 2 } };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenTolerantBufferChanged()
    {
        UnseenTolerantBufferHolder actual = new();
        UnseenTolerantBufferHolder expected = new();
        actual.Buffer[2] = 7;
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenStrictBufferUnchanged()
    {
        UnseenStrictBufferHolder actual = new();
        UnseenStrictBufferHolder expected = new();
        actual.Buffer[1] = 4;
        expected.Buffer[1] = 4;
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptListBuffer))]
    private static object? UnseenStructHoldingKeptListBufferFirstElementChanged()
    {
        List<int> shared = [2];
        UnseenStructHolder actual = new();
        UnseenStructHolder expected = new();
        actual.Inner.Buffer[0] = [9];
        expected.Inner.Buffer[0] = [0];
        actual.Inner.Buffer[2] = shared;
        expected.Inner.Buffer[2] = shared;
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? OldUnseenIntBufferHolderCompared()
    {
        UnseenIntBufferHolder original = new();
        original.Buffer[0] = 1;
        UnseenIntBufferHolder copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptIntBuffer))]
    private static object? KeptIntBufferLaterElementChanged()
    {
        KeptIntBufferHolder actual = new();
        KeptIntBufferHolder expected = new();
        actual.Buffer[2] = 7;
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptListBuffer))]
    private static object? KeptListBufferEqualLists()
    {
        KeptListBufferHolder actual = new();
        KeptListBufferHolder expected = new();
        for (int i = 0; i < 3; i++)
        {
            actual.Buffer[i] = [i];
            expected.Buffer[i] = [i];
        }

        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenIntBufferLaterElementChanged()
    {
        UnseenIntBufferHolder actual = new();
        UnseenIntBufferHolder expected = new();
        actual.Buffer[2] = 7;
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenBoxedBufferAsObject()
    {
        UnseenBoxedBuffer actualBuffer = default;
        UnseenBoxedBuffer expectedBuffer = default;
        actualBuffer[2] = 7;
        expectedBuffer[2] = 7;
        object actual = actualBuffer;
        object expected = expectedBuffer;
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptBadgeBuffer))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptBadge))]
    private static object? KeptBadgeBufferUnchanged()
    {
        KeptBadgeBufferHolder actual = new();
        KeptBadgeBufferHolder expected = new();
        actual.Buffer[1] = new KeptBadge { Tag = 1, Name = "gold" };
        expected.Buffer[1] = new KeptBadge { Tag = 1, Name = "gold" };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptListBuffer))]
    private static object? OldKeptListBufferElementChangedInPlace()
    {
        KeptListBufferHolder original = new();
        for (int i = 0; i < 3; i++)
        {
            original.Buffer[i] = [i];
        }

        KeptListBufferHolder copy = Contract.Old(() => original);
        original.Buffer[2].Add(9);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptTolerantBuffer))]
    private static object? KeptTolerantBufferElementChanged()
    {
        KeptTolerantBufferHolder actual = new();
        KeptTolerantBufferHolder expected = new();
        actual.Buffer[2] = 7;
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptListBuffer))]
    private static object? UnseenStructHoldingKeptListBufferLaterElementChanged()
    {
        List<int> shared = [0];
        UnseenStructHolder actual = new();
        UnseenStructHolder expected = new();
        actual.Inner.Buffer[0] = shared;
        expected.Inner.Buffer[0] = shared;
        actual.Inner.Buffer[2] = [9];
        expected.Inner.Buffer[2] = [2];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static string? OldUnseenIntBufferHolder()
    {
        UnseenIntBufferHolder original = new();
        original.Buffer[0] = 1;
        UnseenIntBufferHolder? copy = Contract.Old(() => original);
        return copy is null ? null : "copied";
    }

    private static IEnumerable<int> UptoByLocalFunction(int last)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(last);
        return Impl();

        IEnumerable<int> Impl()
        {
            for (int number = 1; number <= last; number++)
            {
                yield return number;
            }
        }
    }

    private static IEnumerable<int> ScaledByLocalFunction(int[] numbers, Func<int, int> scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        return Impl();

        IEnumerable<int> Impl()
        {
            foreach (int number in numbers)
            {
                yield return scale(number);
            }
        }
    }

    private static object? NestedCapturingIteratorAgainstListEqual()
    {
        List<int> expected = [1, 2, 3];
        return NoResult(() =>
            Contract.EnsureAssignable(
                new NumbersHolder { Items = UptoByLocalFunction(3) },
                new NumbersHolder { Items = expected }
            )
        );
    }

    private static object? NestedCapturingIteratorAgainstListDiffer()
    {
        List<int> expected = [1, 2, 4];
        return NoResult(() =>
            Contract.EnsureAssignable(
                new NumbersHolder { Items = UptoByLocalFunction(3) },
                new NumbersHolder { Items = expected }
            )
        );
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075",
        Justification = "The fields are only counted, to record what Native AOT shows for a type nothing preserves."
    )]
    private static string CapturingIteratorAgainstListEqual()
    {
        IEnumerable<int> actual = UptoByLocalFunction(3);
        List<int> expected = [1, 2, 3];
        int fields = actual
            .GetType()
            .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Length;
        string entries = ViolationEntriesOf(() => Contract.EnsureAssignable<IEnumerable<int>>(actual, expected));
        return $"fields={fields}|{entries}";
    }

    private static object? CapturingIteratorAgainstListDifferAsObject()
    {
        object expected = new List<int> { 1, 2, 4 };
        return NoResult(() => Contract.EnsureAssignable<object>(UptoByLocalFunction(3), expected));
    }

    private static object? CapturingIteratorsOfDifferentDelegatesEqual() =>
        NoResult(static () =>
            Contract.EnsureAssignable(
                ScaledByLocalFunction([1, 2], static number => number * 2),
                ScaledByLocalFunction([1, 2], static number => number + number)
            )
        );

    private static string GeneratedTaggedCursorChanged() =>
        ViolationEntriesOf(static () =>
            Contract.EnsureAssignable(new GeneratedTaggedCursor { Tag = "b" }, new GeneratedTaggedCursor { Tag = "a" })
        );

    private static string GeneratedTaggedBagChanged() =>
        ViolationEntriesOf(static () =>
            Contract.EnsureAssignable(new GeneratedTaggedBag { Tag = "b" }, new GeneratedTaggedBag { Tag = "a" })
        );

    private static string FileBagChanged() =>
        ViolationEntriesOf(static () =>
            Contract.EnsureAssignable(new FileBag { Extra = 2 }, new FileBag { Extra = 1 })
        );

    private static object? NestedCollectionExpressionUnchanged()
    {
        ReadOnlyNumbersHolder holder = new() { Items = [1, 2, 3] };
        ReadOnlyNumbersHolder old = Contract.Old(() => holder);
        return NoResult(() => Contract.EnsureAssignable(holder, old));
    }

    private static object? NestedCollectionExpressionChanged()
    {
        ReadOnlyNumbersHolder holder = new() { Items = [1, 2, 3] };
        ReadOnlyNumbersHolder old = Contract.Old(() => holder);
        holder.Items = [.. holder.Items, 4];
        return NoResult(() => Contract.EnsureAssignable(holder, old));
    }

    private static object? TopLevelCollectionExpressionsEqual()
    {
        IReadOnlyList<int> actual = [1, 2, 3];
        IReadOnlyList<int> expected = [1, 2, 3];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static string TopLevelCollectionExpressionsDiffer()
    {
        IReadOnlyList<int> actual = [1, 2, 3];
        IReadOnlyList<int> expected = [1, 2, 4];
        return ViolationEntriesOf(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? TopLevelEnumerators() =>
        NoResult(static () => Contract.EnsureAssignable(CountUpTo(2), CountUpTo(2)));

    // A yield method that returns only an enumerator.
    private static IEnumerator<int> CountUpTo(int last)
    {
        for (int number = 1; number <= last; number++)
        {
            yield return number;
        }
    }

    private static IEnumerable<int> CountTo(int last)
    {
        for (int number = 1; number <= last; number++)
        {
            yield return number;
        }
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicFields, typeof(UnseenOrder.State))]
    private static object? UnseenOrderWithPreservedState()
    {
        TicketBase actual = new UnseenOrder { Status = UnseenOrder.State.Closed };
        TicketBase expected = new UnseenOrder { Status = UnseenOrder.State.Closed };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? NestedIteratorsEqual() =>
        NoResult(static () =>
            Contract.EnsureAssignable(
                new NumbersHolder { Items = CountTo(2) },
                new NumbersHolder { Items = CountTo(2) }
            )
        );

    private static object? NestedIteratorsDiffer() =>
        NoResult(static () =>
            Contract.EnsureAssignable(
                new NumbersHolder { Items = CountTo(3) },
                new NumbersHolder { Items = CountTo(2) }
            )
        );

    private static object? TopLevelIteratorsEqual() =>
        NoResult(static () => Contract.EnsureAssignable(CountTo(2), CountTo(2)));

    private static string TopLevelIteratorsDiffer() =>
        ViolationEntriesOf(static () => Contract.EnsureAssignable(CountTo(3), CountTo(2)));

    private static object? IteratorAgainstListEqual()
    {
        List<int> expected = [1, 2];
        return NoResult(() => Contract.EnsureAssignable<IEnumerable<int>>(CountTo(2), expected));
    }

    private static object? IteratorAgainstListDiffer()
    {
        List<int> expected = [1, 2];
        return NoResult(() => Contract.EnsureAssignable<IEnumerable<int>>(CountTo(3), expected));
    }

    private static object? UnseenInnerAsObject()
    {
        object actual = new UnseenOuter.Inner { Depth = 1 };
        object expected = new UnseenOuter.Inner { Depth = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(KeptGenericTicket<int>))]
    private static object? PreservedGenericTicketChanged()
    {
        TicketBase actual = new KeptGenericTicket<int> { Number = 1, Value = 3 };
        TicketBase expected = new KeptGenericTicket<int> { Number = 1, Value = 2 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? LinqQueriesAsObject()
    {
        object actual = s_numbers.Select(static number => number + 1);
        object expected = s_numbers.Select(static number => number + 1);
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static DateTime Noon(int ticks) => new DateTime(2026, 11, 2, 12, 0, 0, DateTimeKind.Utc).AddTicks(ticks);

    private static object? EqualDateTimesAsObject()
    {
        object actual = Noon(0);
        object expected = Noon(0);
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnequalDateTimesAsObject()
    {
        object actual = Noon(1);
        object expected = Noon(0);
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnchangedDecimalAsComparable()
    {
        IComparable price = 12.50m;
        IComparable? old = Contract.Old(() => price);
        return NoResult(() => Contract.EnsureAssignable(price, old));
    }

    private static object? ChangedDecimalAsComparable()
    {
        IComparable price = 12.50m;
        IComparable? old = Contract.Old(() => price);
        price = 13.75m;
        return NoResult(() => Contract.EnsureAssignable(price, old));
    }

    private static object? UnseenTicketAsObject()
    {
        object actual = new UnseenTicket { Seat = 1 };
        object expected = new UnseenTicket { Seat = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(SeenTicket))]
    private static object? SeenTicketAsObjectChanged()
    {
        object actual = new SeenTicket { Seat = 2 };
        object expected = new SeenTicket { Seat = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(SeenTicket))]
    private static object? SeenTicketAsObjectUnchanged()
    {
        object actual = new SeenTicket { Seat = 1 };
        object expected = new SeenTicket { Seat = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenDerivedTicketUnchanged()
    {
        TicketBase actual = new UnseenDerivedTicket { Number = 1, Holder = "a" };
        TicketBase expected = new UnseenDerivedTicket { Number = 1, Holder = "a" };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenDerivedTicketChanged()
    {
        TicketBase actual = new UnseenDerivedTicket { Number = 1, Holder = "b" };
        TicketBase expected = new UnseenDerivedTicket { Number = 1, Holder = "a" };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(SeenDerivedTicket))]
    private static object? SeenDerivedTicketChanged()
    {
        TicketBase actual = new SeenDerivedTicket { Number = 1, Holder = "b" };
        TicketBase expected = new SeenDerivedTicket { Number = 1, Holder = "a" };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenDrawingRandomUnchanged()
    {
        Random actual = new UnseenDrawingRandom(1) { Draws = 3 };
        Random expected = new UnseenDrawingRandom(1) { Draws = 3 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenPlainRandomUnchanged()
    {
        Random actual = new UnseenPlainRandom(1);
        Random expected = new UnseenPlainRandom(1);
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(SeenPlainRandom))]
    private static object? SeenPlainRandomOtherSeed()
    {
        Random actual = new SeenPlainRandom(1);
        Random expected = new SeenPlainRandom(2);
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? UnseenStatelessTicketUnchanged()
    {
        TicketBase actual = new UnseenStatelessTicket { Number = 1 };
        TicketBase expected = new UnseenStatelessTicket { Number = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(SeenStatelessTicket))]
    private static object? SeenStatelessTicketUnchanged()
    {
        TicketBase actual = new SeenStatelessTicket { Number = 1 };
        TicketBase expected = new SeenStatelessTicket { Number = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? GenericTicketUnchanged()
    {
        TicketBase actual = new GenericTicket<int> { Number = 1, Value = 2 };
        TicketBase expected = new GenericTicket<int> { Number = 1, Value = 2 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? IntQueueAsObject()
    {
        Queue<int> actual = new();
        actual.Enqueue(1);
        Queue<int> expected = new();
        expected.Enqueue(1);
        return NoResult(() => Contract.EnsureAssignable<object>(actual, expected));
    }

    private static object? TicketPassedAsTChanged() =>
        NoResult(static () =>
            Contract.EnsureAssignable(new TicketPassedAsT { Seat = 2 }, new TicketPassedAsT { Seat = 1 })
        );

    private static object? TicketPassedAsTAsObjectUnchanged()
    {
        object actual = new TicketPassedAsT { Seat = 1 };
        object expected = new TicketPassedAsT { Seat = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? TicketPassedAsTAsObjectChanged()
    {
        object actual = new TicketPassedAsT { Seat = 2 };
        object expected = new TicketPassedAsT { Seat = 1 };
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(VisibleParent))]
    private static object? NestedInheritingChild() =>
        NoResult(static () =>
            Contract.EnsureAssignable(
                new ParentHolder { Part = new InheritingChild { Level = 1 } },
                new ParentHolder { Part = new InheritingChild { Level = 1 } }
            )
        );

    private static object? AutoPropertyAssignableByPropertyName() =>
        NoResult(static () =>
            Contract.EnsureAssignable(new KeptCounterDerived(1) { P = 2 }, new KeptCounterDerived(1) { P = 1 }, "^P$")
        );

    private static int[,] Grid(int last) =>
        new[,]
        {
            { 1, 2 },
            { 3, last },
        };

    private static object? GridArraysEqual()
    {
        int[,] actual = Grid(last: 4);
        int[,] expected = Grid(last: 4);
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? GridArraysDiffer()
    {
        int[,] actual = Grid(last: 4);
        int[,] expected = Grid(last: 5);
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? ByteArraysEqual()
    {
        byte[] actual = [1, 2];
        byte[] expected = [1, 2];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? ByteArraysDiffer()
    {
        byte[] actual = [1, 2];
        byte[] expected = [1, 3];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? FloatArraysEqualByEquals()
    {
        float[] actual = [float.NaN, 0f];
        float[] expected = [float.NaN, -0f];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? EnumArraysEqual()
    {
        DayOfWeek[] actual = [DayOfWeek.Monday, DayOfWeek.Friday];
        DayOfWeek[] expected = [DayOfWeek.Monday, DayOfWeek.Friday];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static object? EnumArraysDiffer()
    {
        DayOfWeek[] actual = [DayOfWeek.Monday, DayOfWeek.Friday];
        DayOfWeek[] expected = [DayOfWeek.Monday, DayOfWeek.Sunday];
        return NoResult(() => Contract.EnsureAssignable(actual, expected));
    }

    private static unsafe object? FunctionPointerArrayEnsured() =>
        NoResult(static () => Contract.EnsureImmutableCollection(new delegate* <void>[] { &NoOperation }));

    private static void NoOperation() { }

    private static object? FrozenDictionariesOfEqualContent()
    {
        static FrozenDictionary<string, int> Counts() =>
            new Dictionary<string, int>(StringComparer.Ordinal) { ["a"] = 1, ["b"] = 2 }.ToFrozenDictionary(
                StringComparer.Ordinal
            );

        return NoResult(static () =>
            Contract.EnsureAssignable(
                new FrozenDictionaryHolder { Counts = Counts() },
                new FrozenDictionaryHolder { Counts = Counts() }
            )
        );
    }

    private static object? SharedInstanceComparedWithOld()
    {
        using CountingTokenSource source = new();
        return NoResult(source.Use);
    }

    private static object? SharedInstanceThroughAnInterface()
    {
        using CountingTokenSource source = new();
        return NoResult(() => Contract.EnsureAssignable<IDisposable>(source, source));
    }

    private static string? OldList()
    {
        List<string> original = ["a"];
        List<string>? copy = Contract.Old(() => original);
        return copy is null ? null : string.Join('|', copy) + $"|sameInstance={ReferenceEquals(copy, original)}";
    }

    private static string? OldOnlyPrivateReference()
    {
        OldOnlyTally original = new();
        OldOnlyTally? copy = Contract.Old(() => original);
        original.Bump();
        return copy is null ? null : $"copy={copy.Count}|original={original.Count}";
    }

    private static T OldThrough<
        [DynamicallyAccessedMembers(
            DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields
        )]
            T
    >(Func<T> supplier) => Contract.Old(supplier);

    private static string? ForwardedPrivateReference()
    {
        ForwardedTally original = new();
        ForwardedTally? copy = OldThrough(() => original);
        original.Bump();
        return copy is null ? null : $"copy={copy.Count}|original={original.Count}";
    }

    private static string? BaseMethodRuntimeType()
    {
        SnapshotShape? copy = new SnapshotCircle { Radius = 5 }.Snapshot();
        return copy is null ? null : $"derived={copy is SnapshotCircle}|radius={(copy as SnapshotCircle)?.Radius}";
    }

    private static string? NestedUnpreserved()
    {
        HiddenNestOuter original = new()
        {
            Inner = new HiddenNestInner
            {
                Value = 3,
                Leaf = new HiddenLeaf { Value = 4 },
            },
        };
        HiddenNestOuter? copy = Contract.Old(() => original);
        original.Inner.Value = 8;
        original.Inner.Leaf.Value = 9;
        return copy is null ? null : $"inner={copy.Inner.Value}|leaf={copy.Inner.Leaf.Value}";
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(PreservedNestInner))]
    private static string? NestedPreserved()
    {
        PreservedNestOuter original = new()
        {
            Inner = new PreservedNestInner
            {
                Value = 3,
                Leaf = new PreservedLeaf { Value = 4 },
            },
        };
        PreservedNestOuter? copy = Contract.Old(() => original);
        original.Inner.Value = 8;
        original.Inner.Leaf.Value = 9;
        return copy is null ? null : $"inner={copy.Inner.Value}|leaf={copy.Inner.Leaf.Value}";
    }

    private static object? HiddenBaseListIndexerSet()
    {
        HiddenLinesDerived original = new() { Lines = [new HiddenLine("a")] };
        HiddenLinesDerived copy = Contract.Old(() => original);
        original.Lines[0] = new HiddenLine("z");
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(PreservedLinesDerived))]
    private static object? PreservedBaseListAdd()
    {
        PreservedLinesDerived original = new() { Lines = [new PreservedLine("a")] };
        PreservedLinesDerived copy = Contract.Old(() => original);
        original.Lines.Add(new PreservedLine("b"));
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(PreservedLinesDerived))]
    private static object? PreservedBaseListIndexerSet()
    {
        PreservedLinesDerived original = new() { Lines = [new PreservedLine("a")] };
        PreservedLinesDerived copy = Contract.Old(() => original);
        original.Lines[0] = new PreservedLine("z");
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? HiddenSortedListIndexerSet()
    {
        ScoreBoard original = new();
        ScoreBoard copy = Contract.Old(() => original);
        original.Scores["a"] = 2;
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? HiddenSortedListAdd()
    {
        ScoreBoard original = new();
        ScoreBoard copy = Contract.Old(() => original);
        original.Scores.Add("b", 2);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

#if !HIDDEN_DICTIONARY_ENTRY
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(Dictionary<string, int>))]
    private static object? PreservedDictionaryUnchanged()
    {
        PreservedStockSheet original = new() { Stock = new(StringComparer.Ordinal) { ["a"] = 1 } };
        PreservedStockSheet copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(Dictionary<string, CatalogItem>))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(CatalogItem))]
    private static object? CatalogValueChangedEntryVisible() => CatalogValueChanged();
#else
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(CatalogItem))]
    private static object? CatalogValueChangedEntryHidden() => CatalogValueChanged();
#endif

    private static object? CatalogValueChanged()
    {
        Catalog original = new();
        original.Items.Add("a", new CatalogItem { Price = 1 });
        Catalog copy = Contract.Old(() => original);
        original.Items["a"].Price = 2;
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(TagSet))]
    private static object? StructArrayListAdd()
    {
        TagShelf original = new() { Sets = [new TagSet { Tags = ["a"] }] };
        TagShelf copy = Contract.Old(() => original);
        original.Sets[0].Tags.Add("b");
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(OuterTagBox))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(ReadonlyTagBox))]
    private static string? NestedReadonlyStructField()
    {
        TagCabinet original = new() { Box = new OuterTagBox { Inner = new ReadonlyTagBox(["a"]) } };
        TagCabinet? copy = Contract.Old(() => original);
        original.Box.Inner.Tags.Add("b");
        return copy is null ? null : "copy=" + string.Join(',', copy.Box.Inner.Tags);
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(LabelSet))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(LabelSet?))]
    private static string? NullableStructArray()
    {
        LabelRack original = new() { Slots = [null, new LabelSet { Labels = ["a"] }] };
        LabelRack? copy = Contract.Old(() => original);
        original.Slots[1]!.Value.Labels.Add("b");
        return copy is null
            ? null
            : "copy="
                + string.Join(
                    '|',
                    copy.Slots.Select(static slot => slot is { } set ? string.Join(',', set.Labels) : "null")
                );
    }

    private static string? FinalizableCopyNotFinalized()
    {
        FinalizableFixture original = new() { Id = 1 };
        CopyAndDrop(original);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        string result = $"finalized={FinalizableFixture.Finalized}";
        GC.KeepAlive(original);
        return result;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CopyAndDrop(FinalizableFixture original)
    {
        _ = Contract.Old(() => original);
    }

    private static string MethodProbe(Delegate hook)
    {
        try
        {
            return (MethodInfo?)hook.Method is null ? "null" : "readable";
        }
        catch (NotSupportedException)
        {
            return "throws";
        }
    }

    private static string EnsureOutcome(Action ensure)
    {
        try
        {
            ensure();
            return "passed";
        }
        catch (PostconditionViolationException)
        {
            return "violation";
        }
    }

    // "none", "violation", or the ParamName of an ArgumentNullException. Any other exception fails the check.
    private static string CallOutcomeOf(Action call)
    {
        try
        {
            call();
            return "none";
        }
        catch (PostconditionViolationException)
        {
            return "violation";
        }
        catch (ArgumentNullException ex)
        {
            return ex.ParamName ?? "unnamed";
        }
    }

    // "none", or the entries of the violation without their "  - " prefix, separated by '|'. Any other exception
    // fails the check.
    private static string ViolationEntriesOf(Action call)
    {
        const string Header = "Fields were modified that are not marked as assignable:\n";
        const string EntryPrefix = "  - ";
        try
        {
            call();
            return "none";
        }
        catch (PostconditionViolationException ex)
        {
            return !ex.Description.StartsWith(Header, StringComparison.Ordinal)
                ? ex.Description
                : string.Join(
                    '|',
                    ex.Description[Header.Length..]
                        .Split('\n')
                        .Select(static entry =>
                            entry.StartsWith(EntryPrefix, StringComparison.Ordinal)
                                ? entry[EntryPrefix.Length..]
                                : entry
                        )
                );
        }
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.NonPublicFields, typeof(KeptCounterBase))]
    private static string PreservedBasePrivateFieldChanged() =>
        ViolationEntriesOf(static () =>
            Contract.EnsureAssignable(new KeptCounterDerived(2), new KeptCounterDerived(1))
        );

    [DynamicDependency(DynamicallyAccessedMemberTypes.NonPublicFields, typeof(KeptCounterBase))]
    private static object? PreservedBaseOverriddenPropertyAssignable() =>
        NoResult(static () =>
            Contract.EnsureAssignable(
                new KeptCounterDerived(1) { P = 2 },
                new KeptCounterDerived(1) { P = 1 },
                "^(P|<P>k__BackingField)$"
            )
        );

    [DynamicDependency(DynamicallyAccessedMemberTypes.NonPublicFields, typeof(KeptCounterBase))]
    private static string PreservedBaseOverriddenPropertyChanged() =>
        ViolationEntriesOf(static () =>
            Contract.EnsureAssignable(new KeptCounterDerived(1) { P = 2 }, new KeptCounterDerived(1) { P = 1 })
        );

    [DynamicDependency(DynamicallyAccessedMemberTypes.NonPublicFields, typeof(CodedCollection))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.NonPublicFields, typeof(Collection<int>))]
    private static string FrameworkBaseClassWalkStops()
    {
        string frameworkPrivateFields = string.Join(
            ',',
            typeof(Collection<int>)
                .GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(static field => field.IsPrivate)
                .Select(static field => field.Name)
        );
        static CodedCollection Coded(int code)
        {
            CodedCollection collection = new() { Code = code };
            collection.Add(code);
            return collection;
        }

        string entries = ViolationEntriesOf(static () => Contract.EnsureAssignable(Coded(2), Coded(1)));
        return $"{entries}|frameworkPrivateFields={frameworkPrivateFields}";
    }

    private static string SameMethodDelegates()
    {
        Runner runner = new();
        Action first = runner.Run;
        Action second = runner.Run;
        return ReferenceEquals(first, second)
            ? "same-instance"
            : CallOutcomeOf(() => Contract.EnsureAssignable(first, second));
    }

    private static string NullableStructsWithEqualLists()
    {
        ListHolder? first = new ListHolder { Items = [1] };
        ListHolder? second = new ListHolder { Items = [1] };
        return CallOutcomeOf(() => Contract.EnsureAssignable(first, second));
    }

    private static string NullableStructChangedInPlace()
    {
        List<int> items = [1];
        ListHolder? holder = new ListHolder { Items = items };
        ListHolder? old = Contract.Old(() => holder);
        items.Add(2);
        return CallOutcomeOf(() => Contract.EnsureAssignable(holder, old));
    }

    private static string GuardedUserPairing()
    {
        bool ran = false;
        bool nestedRan = false;
        Contract.Require(
            "smoke",
            () =>
            {
                new User("ada@example.com", "Ada").ChangeEmail("ada@byron.example");
                Contract.Require(
                    "smoke nested",
                    () =>
                    {
                        nestedRan = true;
                        return true;
                    }
                );
                ran = true;
                return true;
            }
        );
        return nestedRan ? "guard-cleared"
            : ran ? "ran"
            : "skipped";
    }

    private static string? DelegateEqualsFastPath()
    {
        Comparer<int> comparer = Comparer<int>.Create(static (x, y) => x.CompareTo(y));
        Func<int, int, int> actual = comparer.Compare;
        Func<int, int, int> expected = comparer.Compare;
        string ensure = EnsureOutcome(() =>
            Contract.EnsureAssignable(new CompareHook { Hook = actual }, new CompareHook { Hook = expected })
        );
        return $"method={MethodProbe(actual)}|ensure={ensure}";
    }

    private static string? DelegateSameMethodDifferentTarget()
    {
        Func<int, int, int> actual = Comparer<int>.Create(static (x, y) => x.CompareTo(y)).Compare;
        Func<int, int, int> expected = Comparer<int>.Create(static (x, y) => x.CompareTo(y)).Compare;
        string ensure = EnsureOutcome(() =>
            Contract.EnsureAssignable(new CompareHook { Hook = actual }, new CompareHook { Hook = expected })
        );
        return $"method={MethodProbe(actual)}|ensure={ensure}";
    }

    private static object? HiddenImmutableArrayUnchanged()
    {
        TaggedDerived original = new() { Tags = ["a"] };
        TaggedDerived copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? HiddenImmutableArrayReplaced()
    {
        TaggedDerived original = new() { Tags = ["a"] };
        TaggedDerived copy = Contract.Old(() => original);
        original.Tags = ["z"];
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(List<FrozenSet<string>>))]
    private static object? FrozenSetListElementReplaced()
    {
        FrozenSetListHolder original = new() { Sets = [s_frozenCodes.ToFrozenSet(StringComparer.Ordinal)] };
        FrozenSetListHolder copy = Contract.Old(() => original);
        original.Sets[0] = s_otherFrozenCodes.ToFrozenSet(StringComparer.Ordinal);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? FrozenSetEnumeratorUnchanged()
    {
        FrozenSetEnumeratorHolder original = new()
        {
            Position = s_frozenCodes.ToFrozenSet(StringComparer.Ordinal).GetEnumerator(),
        };
        FrozenSetEnumeratorHolder copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static string? FrozenSharedByOld()
    {
        FrozenHolder original = new() { Codes = s_frozenCodes.ToFrozenSet(StringComparer.Ordinal) };
        FrozenHolder? copy = Contract.Old(() => original);
        return copy is null ? null : $"same={ReferenceEquals(copy.Codes, original.Codes)}";
    }

    private static unsafe object? PointerUnchanged()
    {
        PointerHolder original = new() { Address = (int*)16 };
        PointerHolder copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static unsafe object? PointerChanged()
    {
        PointerHolder original = new() { Address = (int*)16 };
        PointerHolder copy = Contract.Old(() => original);
        original.Address = (int*)32;
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? SpanPropertyUnchanged()
    {
        SpanBytes original = new(1, 2);
        SpanBytes copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? SpanPropertyChanged()
    {
        SpanBytes original = new(1, 2);
        SpanBytes copy = Contract.Old(() => original);
        original.Overwrite(0, 9);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? OnlySpanPropertyUnchanged() =>
        NoResult(static () => Contract.EnsureAssignable(new EmptySpanSource(), new EmptySpanSource()));

    private static object? EncodingUnchanged()
    {
        EncodingHolder original = new()
        {
            Encoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
        };
        EncodingHolder copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    // "none", "violation:<entries>", or "cannot compare". Any other exception fails the check.
    private static string ByRefLikeOutcomeOf(Action call)
    {
        try
        {
            string entries = ViolationEntriesOf(call);
            return string.Equals(entries, "none", StringComparison.Ordinal) ? entries : "violation:" + entries;
        }
        catch (InvalidOperationException ex)
            when (ex.Message.StartsWith("EnsureAssignable cannot compare", StringComparison.Ordinal))
        {
            return "cannot compare";
        }
    }

    // What reflection lists for the runtime type of value: instance fields, public instance properties, and whether
    // a property named propertyName is among them.
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2075",
        Justification = "The members are only counted, to record what Native AOT shows for the type."
    )]
    private static string ListingOf(object value, string propertyName)
    {
        Type type = value.GetType();
        int fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Length;
        PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        bool listed = properties.Any(p => string.Equals(p.Name, propertyName, StringComparison.Ordinal));
        return $"fields={fields}|properties={properties.Length}|{propertyName}={listed}";
    }

    private static string EncodingReplaced()
    {
        EncodingHolder original = new()
        {
            Encoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
        };
        EncodingHolder copy = Contract.Old(() => original);
        original.Encoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        string outcome = ByRefLikeOutcomeOf(() => Contract.EnsureAssignable(original, copy));
        return $"{ListingOf(original.Encoding, "Preamble")}|{outcome}";
    }

    private static void KeepPublicProperties<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TKept
    >() { }

    private static string PropertiesOnlySpanStateChanged()
    {
        KeepPublicProperties<PropertiesOnlySpanState>();
        // Two instances, not Old: how Old copies a type whose fields are hidden is not what is measured here.
        SpanStateHolder original = new() { State = new PropertiesOnlySpanState(1, 2) };
        SpanStateHolder expected = new() { State = new PropertiesOnlySpanState(1, 2) };
        original.State.Replace([9]);
        string outcome = ByRefLikeOutcomeOf(() => Contract.EnsureAssignable(original, expected));
        return $"{ListingOf(original.State, "Bytes")}|{outcome}";
    }

    private static string RefStructPropertyUnchanged()
    {
        SlidingWindow original = new(start: 3);
        SlidingWindow copy = Contract.Old(() => original);
        return ByRefLikeOutcomeOf(() => Contract.EnsureAssignable(original, copy));
    }

    private static string RefStructPropertyChanged()
    {
        SlidingWindow original = new(start: 3);
        SlidingWindow copy = Contract.Old(() => original);
        original.Move(5);
        return ByRefLikeOutcomeOf(() => Contract.EnsureAssignable(original, copy));
    }

    private static RingNode NewRing()
    {
        RingNode first = new() { Value = 1 };
        RingNode second = new() { Value = 2, Next = first };
        first.Next = second;
        return first;
    }

    private static object? CyclicUnchanged()
    {
        RingNode original = NewRing();
        RingNode copy = Contract.Old(() => original);
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    private static object? CyclicChanged()
    {
        RingNode original = NewRing();
        RingNode copy = Contract.Old(() => original);
        original.Next!.Value = 9;
        return NoResult(() => Contract.EnsureAssignable(original, copy));
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(PreservedInner))]
    private static object? PreservedChanged() =>
        NoResult(static () =>
            Contract.EnsureAssignable(
                new PreservedOuter { Inner = new PreservedInner { Value = "b" } },
                new PreservedOuter { Inner = new PreservedInner { Value = "a" } }
            )
        );

    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(PreservedInner))]
    private static object? PreservedUnchanged() =>
        NoResult(static () =>
            Contract.EnsureAssignable(
                new PreservedOuter { Inner = new PreservedInner { Value = "a" } },
                new PreservedOuter { Inner = new PreservedInner { Value = "a" } }
            )
        );
}

// Passed as T. A C# 11 file class of this program that implements IEnumerable<int> itself and has state of its own;
// its enumerator throws, so a comparison that enumerates it fails.
file sealed class FileBag : IEnumerable<int>
{
    public int Extra;

    public IEnumerator<int> GetEnumerator() => throw new NotSupportedException("A FileBag is not enumerated.");

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
