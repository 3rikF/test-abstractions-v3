
using ErikForwerk.TestAbstractions.v3.Tools;
using Xunit;

namespace ErikForwerk.TestAbstractions.v3.Tests;

public sealed class AutoPropertiesDifferentTests
{
	//-----------------------------------------------------------------------------------------------------------------
	#region Nested Types

	private enum EChoice { First, Second, Alias = Second }

	private enum ESingle { Only, Alias = Only }

	private sealed class FlatValues
	{
		public bool Flag { get; set; }
		public string? Text { get; set; }
		public int Number { get; set; }
		public decimal Decimal { get; set; }
		public char Character { get; set; }
		public EChoice Choice { get; set; }
		public DateTime DateTime { get; set; }
		public DateTimeOffset Offset { get; set; }
		public DateOnly Date { get; set; }
		public TimeOnly Time { get; set; }
		public Guid Id { get; set; }
		public Uri? Uri { get; set; }
		public int? Present { get; set; }
		public int? Absent { get; set; }
	}

	private sealed class Leaf
	{
		public bool Flag { get; set; }
		public string? Text { get; set; }
	}

	private sealed class Tree
	{
		public Leaf? Child { get; set; }
		public int[] Numbers { get; set; } = [];
		public List<Leaf> Leaves { get; set; } = [];
		public IEnumerable<bool> Flags { get; set; } = [];
		public ICollection<string?> Strings { get; set; } = [];
	}

	private sealed class Box<T>
	{
		public T Value { get; set; } = default!;
	}

	private sealed class ReadOnlyValue
	{
		public int MutableValue { get; set; }
		public int ImmutableValue => 1;
	}

	private sealed class IndexerValue
	{
		public int this[int index] { get => index; set { } }
	}

	private sealed class IgnoredSetter
	{
		public int Value { get => 0; set { } }
	}

	private sealed class EmptyStringSetter
	{
		public string? Value { get => ""; set { } }
	}

	private sealed class EmptyCollectionSetter
	{
		public IEnumerable<int>? Value { get => []; set { } }
	}

	private sealed class Cycle
	{
		public Cycle? Next { get; set; }
	}

	private sealed class ZeroRandom : Random
	{
		public override int Next()
			=> 0;
		public override int Next(int maxValue)
			=> 0;
		public override int Next(int minValue, int maxValue)
			=> minValue;
		public override long NextInt64(long minValue, long maxValue)
			=> minValue;
		public override double NextDouble()
			=> 0;
		public override void NextBytes(byte[] buffer)
			=> Array.Clear(buffer);
	}

	#endregion Nested Types

	//-----------------------------------------------------------------------------------------------------------------
	#region Test Methods

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("existing")]
	public void GenerateDifferentFrom_FlatValues_EveryPropertyDiffers(string? testText)
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut	= new();
		FlatValues testInput	= new()
		{
			Flag		= true, Text = testText, Number = 42, Decimal = 1m, Character = 'A', Choice = EChoice.First,
			DateTime	= new DateTime(2020, 1, 1), Offset = DateTimeOffset.UnixEpoch, Date = new DateOnly(2020, 1, 1),
			Time		= new TimeOnly(12, 0), Id = Guid.Parse("e23626e0-9e2f-4994-931d-2ac5d55cd159"),
			Uri			= new Uri("https://example.com/original"), Present = 123
		};

		//--- Act -------------------------------------------------------------
		FlatValues result = sut.GenerateDifferentFrom(testInput);

		//--- Assert ----------------------------------------------------------
		Assert.NotSame(testInput,				result);
		Assert.False(result.Flag);
		Assert.False(string.IsNullOrEmpty(result.Text));
		Assert.NotEqual(testInput.Text,			result.Text);
		Assert.NotEqual(testInput.Number,		result.Number);
		Assert.NotEqual(testInput.Decimal,		result.Decimal);
		Assert.NotEqual(testInput.Character,	result.Character);
		Assert.Equal(EChoice.Second, result.Choice);
		Assert.NotEqual(testInput.DateTime,		result.DateTime);
		Assert.NotEqual(testInput.Offset,		result.Offset);
		Assert.NotEqual(testInput.Date,			result.Date);
		Assert.NotEqual(testInput.Time,			result.Time);
		Assert.NotEqual(testInput.Id,			result.Id);
		Assert.NotEqual(testInput.Uri,			result.Uri);
		Assert.Null(result.Present);
		Assert.NotNull(result.Absent);
		Assert.True(testInput.Flag);
		Assert.Equal(testText, testInput.Text);
	}

	[Fact]
	public void GenerateDifferentFrom_NestedObjectsAndCollections_EveryCorrespondingValueDiffers()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut	= new();
		Tree testInput		= new()
		{
			Child	= new Leaf { Flag = true, Text = "child" }, Numbers = [1, 2],
			Leaves = [new Leaf { Flag = false, Text = "leaf" }], Flags = [true, false], Strings = [null, ""]
		};

		//--- Act -------------------------------------------------------------
		Tree result = sut.GenerateDifferentFrom(testInput);

		//--- Assert ----------------------------------------------------------
		Assert.NotNull(result.Child);
		Assert.False(result.Child.Flag);
		Assert.NotEqual(testInput.Child.Text, result.Child.Text);
		Assert.Equal(2, result.Numbers.Length);
		Assert.All(testInput.Numbers.Zip(result.Numbers), pair => Assert.NotEqual(pair.First, pair.Second));
		Leaf resultLeaf = Assert.Single(result.Leaves);
		Assert.True(resultLeaf.Flag);
		Assert.NotEqual(testInput.Leaves[0].Text, resultLeaf.Text);
		Assert.Equal(new[] { false, true }, result.Flags);
		Assert.All(result.Strings, value => Assert.False(string.IsNullOrEmpty(value)));
		Assert.Equal(new[] { 1, 2 }, testInput.Numbers);
	}

	[Fact]
	public void GenerateDifferentFrom_NullAndEmptyValues_PopulatesThem()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut	= new();
		Tree testInput		= new();

		//--- Act -------------------------------------------------------------
		Tree result = sut.GenerateDifferentFrom(testInput);

		//--- Assert ----------------------------------------------------------
		Assert.NotNull(result.Child);
		Assert.False(string.IsNullOrEmpty(result.Child.Text));
		_ = Assert.Single(result.Numbers);
		_ = Assert.Single(result.Leaves);
		_ = Assert.Single(result.Flags);
		_ = Assert.Single(result.Strings);
	}

	[Fact]
	public void GenerateDifferentFrom_RepeatedRandomCollisions_UsesDifferentFallbacks()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut		= new(new ZeroRandom());
		FlatValues testInput	= new()
		{
			Text = "00000000-0000-0000-0000-000000000000", Number = int.MinValue, Decimal = 0,
			Character = '\0', DateTime = DateTime.MinValue, Offset = DateTimeOffset.MinValue,
			Date = DateOnly.MinValue, Time = TimeOnly.MinValue, Id = Guid.Empty,
			Uri = new Uri("https://example.com/00000000-0000-0000-0000-000000000000")
		};

		//--- Act -------------------------------------------------------------
		FlatValues result = sut.GenerateDifferentFrom(testInput);

		//--- Assert ----------------------------------------------------------
		Assert.NotEqual(testInput.Text,			result.Text);
		Assert.NotEqual(testInput.Number,		result.Number);
		Assert.NotEqual(testInput.Decimal,		result.Decimal);
		Assert.NotEqual(testInput.Character,	result.Character);
		Assert.NotEqual(testInput.DateTime,		result.DateTime);
		Assert.NotEqual(testInput.Offset,		result.Offset);
		Assert.NotEqual(testInput.Date,			result.Date);
		Assert.NotEqual(testInput.Time,			result.Time);
		Assert.NotEqual(testInput.Id,			result.Id);
		Assert.NotEqual(testInput.Uri,			result.Uri);
	}

	[Theory]
	[InlineData((byte)0)]
	[InlineData((sbyte)0)]
	[InlineData((short)0)]
	[InlineData((ushort)0)]
	[InlineData(0)]
	[InlineData(0U)]
	[InlineData(0L)]
	[InlineData(0UL)]
	[InlineData(0f)]
	[InlineData(0d)]
	public void GenerateDifferentFrom_BoxedNumericValues_PreservesTypeAndDiffers(object testValue)
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut		= new(new ZeroRandom());
		Box<object> testInput	= new() { Value = testValue };

		//--- Act -------------------------------------------------------------
		Box<object> result = sut.GenerateDifferentFrom(testInput);

		//--- Assert ----------------------------------------------------------
		Assert.Equal(testValue.GetType(), result.Value.GetType());
		Assert.NotEqual(testValue, result.Value);
	}

	[Fact]
	public void GenerateDifferentFrom_SingleValuedEnum_ThrowsButNullableCanToggle()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut				= new();
		Box<ESingle> testInput			= new() { Value = ESingle.Only };
		Box<ESingle?> testNullableInput	= new() { Value = ESingle.Only };

		//--- Act -------------------------------------------------------------
		InvalidOperationException result	= Assert.Throws<InvalidOperationException>(() => sut.GenerateDifferentFrom(testInput));
		Box<ESingle?> nullableResult		= sut.GenerateDifferentFrom(testNullableInput);
		Box<ESingle?> populatedResult		= sut.GenerateDifferentFrom(new Box<ESingle?>());

		//--- Assert ----------------------------------------------------------
		Assert.Contains("Value", result.Message);
		Assert.Null(nullableResult.Value);
		Assert.Equal(ESingle.Only, populatedResult.Value);
	}

	[Theory]
	[InlineData(typeof(ReadOnlyValue))]
	[InlineData(typeof(IndexerValue))]
	[InlineData(typeof(Box<CancellationToken>))]
	[InlineData(typeof(Box<int[,]>))]
	public void GenerateDifferentFrom_UnsupportedProperties_ThrowsException(Type testType)
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut	= new();
		object testInput	= Activator.CreateInstance(testType)!;

		//--- Act -------------------------------------------------------------
		NotSupportedException result = Assert.Throws<NotSupportedException>(
			() => sut.GenerateDifferentFrom(testInput));

		//--- Assert ----------------------------------------------------------
		Assert.Contains(testType.Name, result.Message);
	}

	[Fact]
	public void GenerateDifferentFrom_IgnoreReadOnlyProperties_SkipsThemRecursively()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut = new();
		Box<ReadOnlyValue> testInput = new() { Value = new ReadOnlyValue { MutableValue = 42 } };
		Box<List<ReadOnlyValue>> collectionInput = new() { Value = [new ReadOnlyValue { MutableValue = 24 }] };

		//--- Act -------------------------------------------------------------
		Box<ReadOnlyValue> result = sut.GenerateDifferentFrom(testInput, ignoreReadOnlyProperties: true);
		Box<List<ReadOnlyValue>> collectionResult = sut.GenerateDifferentFrom(collectionInput, ignoreReadOnlyProperties: true);

		//--- Assert ----------------------------------------------------------
		Assert.NotEqual(testInput.Value.MutableValue, result.Value.MutableValue);
		Assert.Equal(testInput.Value.ImmutableValue, result.Value.ImmutableValue);
		Assert.NotEqual(collectionInput.Value[0].MutableValue, collectionResult.Value[0].MutableValue);
		Assert.Equal(collectionInput.Value[0].ImmutableValue, collectionResult.Value[0].ImmutableValue);
	}

	[Fact]
	public void GenerateDifferentFrom_IgnoreReadOnlyProperties_StillRejectsIndexers()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut = new();
		IndexerValue testInput = new();

		//--- Act -------------------------------------------------------------
		NotSupportedException result = Assert.Throws<NotSupportedException>(
			() => sut.GenerateDifferentFrom(testInput, ignoreReadOnlyProperties: true));

		//--- Assert ----------------------------------------------------------
		Assert.Contains(nameof(IndexerValue), result.Message);
	}

	[Fact]
	public void GenerateDifferentFrom_IgnoredSetter_ThrowsException()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut		= new();
		IgnoredSetter testInput	= new();

		//--- Act -------------------------------------------------------------
		InvalidOperationException result = Assert.Throws<InvalidOperationException>(
			() => sut.GenerateDifferentFrom(testInput));

		//--- Assert ----------------------------------------------------------
		Assert.Contains("Value", result.Message);
	}

	[Fact]
	public void GenerateDifferentFrom_PolymorphicCollections_DiffersByElement()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut		= new();
		Box<object> testInput	= new() { Value = new List<int> { 1, 2 } };

		//--- Act -------------------------------------------------------------
		Box<object> result = sut.GenerateDifferentFrom(testInput);

		//--- Assert ----------------------------------------------------------
		List<int> values = Assert.IsType<List<int>>(result.Value);
		Assert.Equal(2, values.Count);
		Assert.NotEqual(1, values[0]);
		Assert.NotEqual(2, values[1]);
	}

	[Theory]
	[InlineData(typeof(EmptyStringSetter))]
	[InlineData(typeof(EmptyCollectionSetter))]
	public void GenerateDifferentFrom_SetterLeavesEmptyValue_ThrowsException(Type testType)
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut	= new();
		object testInput	= Activator.CreateInstance(testType)!;

		//--- Act -------------------------------------------------------------
		InvalidOperationException result = Assert.Throws<InvalidOperationException>(
			() => sut.GenerateDifferentFrom(testInput));

		//--- Assert ----------------------------------------------------------
		Assert.Contains("Value", result.Message);
	}

	[Fact]
	public void GenerateDifferentFrom_UnboundedEnumerable_ThrowsException()
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut				= new();
		Box<IEnumerable<int>> testInput	= new() { Value = Enumerable.Repeat(1, int.MaxValue) };

		//--- Act -------------------------------------------------------------
		NotSupportedException result = Assert.Throws<NotSupportedException>(
			() => sut.GenerateDifferentFrom(testInput));

		//--- Assert ----------------------------------------------------------
		Assert.Contains("10000", result.Message);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void GenerateDifferentFrom_CyclicOrRecursiveInput_ThrowsException(bool testHasCycle)
	{
		//--- Arrange ---------------------------------------------------------
		AutoProperties sut	= new();
		Cycle testInput		= new();
		if (testHasCycle)
			testInput.Next = testInput;

		//--- Act -------------------------------------------------------------
		InvalidOperationException result = Assert.Throws<InvalidOperationException>(
			() => sut.GenerateDifferentFrom(testInput));

		//--- Assert ----------------------------------------------------------
		Assert.Contains("Next", result.Message);
	}

	#endregion Test Methods
}