
using System.Diagnostics.CodeAnalysis;

using ErikForwerk.TestAbstractions.v3.Models;
using ErikForwerk.TestAbstractions.v3.Tools;

using Xunit;
using Xunit.Sdk;

namespace ErikForwerk.TestAbstractions.v3.Tests;

//-----------------------------------------------------------------------------------------------------------------------------------------
using FDTC = CompareHelperTests.FirstDummyTestClass;

//-----------------------------------------------------------------------------------------------------------------------------------------
public sealed class CompareHelperTests(ITestOutputHelper toh) : TestBase(toh)
{
	//-----------------------------------------------------------------------------------------------------------------
	#region Nested Types

	[ExcludeFromCodeCoverage(Justification = Excuses.DUMMY_TEST_CLASS)]
	internal record FirstDummyTestClass
	{
		public FirstDummyTestClass()
		{ }

		public FirstDummyTestClass(string name)
			=> Name = name;

		public string? Name { get; set; }
	}

	[ExcludeFromCodeCoverage(Justification = Excuses.DUMMY_TEST_CLASS)]
	internal sealed class SecondDummyTestClass
	{
		public IEnumerable<int>? Numbers { get; set; }
	}

	[ExcludeFromCodeCoverage(Justification = Excuses.DUMMY_TEST_CLASS)]
	internal sealed class ThirdDummyTestClass
	{
		public IEnumerable<object>? Objects { get; set; }
	}

	[ExcludeFromCodeCoverage(Justification = Excuses.DUMMY_TEST_CLASS)]
	internal sealed record FourthDummyTestClass : FirstDummyTestClass
	{
		public int Extra { get; set; }
	}

	#endregion Nested Types

	//-----------------------------------------------------------------------------------------------------------------
	#region Test Data

	public static TheoryData<bool, IEnumerable<int>?, IEnumerable<int>?> IntegerEnumerableTestData()
	{
		return new()
		{
			{ true,     null,                       null },
			{ true,     Array.Empty<int>(),         Array.Empty<int>() },
			{ true,     Enumerable.Empty<int>(),    Enumerable.Empty<int>() },
			{ true,     new List<int>(),            new List<int>() },

			{ true,      new int[] { 1, 2, 3 },      new int[] { 1, 2, 3 } },
			{ false,    new int[] { 1, 2, 3 },      new int[] { 4, 5, 6 } },
			{ false,    new int[] { 1, 2, 3 },      new int[] { 1, 2, 3, 4} },
			{ false,    new int[] { 1, 2, 3, 4},    new int[] { 1, 2, 3} },
			{ false,    new int[] { 1, 2, 3 },      null },
			{ false,    null,                       new int[] { 1, 2, 3 } },

			{ true,      new List<int>([1, 2, 3]),   new List<int>([1, 2, 3]) },
			{ false,    new List<int>([1, 2, 3]),   new List<int>([1, 2, 3, 4]) },
			{ false,    new List<int>([1, 2, 3]),   null },
			{ false,    null,                       new List<int>([1, 2, 3])},
		};
	}

	public static TheoryData<bool, IEnumerable<object?>?, IEnumerable<object?>?> ObjectEnumerableTestData()
	{
		return new()
		{
			{ true,     null,                                               null },
			{ true,     Array.Empty<FDTC>(),                                Array.Empty<FDTC>() },
			{ true,     Enumerable.Empty<FDTC>(),                           Enumerable.Empty<FDTC>() },
			{ true,     new List<FDTC>(),                                   new List<FDTC>() },

			{ true,      new FDTC[] { new("A"), new("B")},                   new FDTC[] { new("A"), new("B") } },
			{ false,    new FDTC[] { new("A"), new("B")},                   new FDTC[] {new("E"), new("F")} },
			{ false,    new FDTC[] { new("A"), new("B")},                   new FDTC[] {new("A"), new("B"), new("C")} },
			{ false,    new FDTC[] { new("A"), new("B"), new("C")},         new FDTC[] {new("A"), new("B")} },

			{ false, new FDTC[] { new("A"), new("B")},                   null },
			{ false,    null,                                               new FDTC[] {new("A"), new("B")} },

			{ true,      new List<FDTC>([new FDTC("A"), new FDTC("B")]),     new List<FDTC>([new FDTC("A"), new FDTC("B")]) },
			{ false,    new List<FDTC>([new FDTC("A"), new FDTC("B")]),     null },
			{ false,    new List<FDTC>([new FDTC("A"), new FDTC("B")]),     new List<FDTC>([new FDTC("A"), new FDTC("B"), new FDTC("C")]) },
			{ false,    null,                                               new List<FDTC>([ new FDTC("A"), new FDTC("B")])},
		};
	}

	#endregion Test Data

	//-----------------------------------------------------------------------------------------------------------------
	#region Test Methods

	[Fact]
	public void CompareTestHelper_AssertEqual_WhenBothObjectsAreNull_DoesNotThrow()
	{
		CompareHelper.AssertEqual(null, null, TestConsole);
	}

	[Theory]
	[InlineData(true, false, false)]
	[InlineData(true, true, true)]
	[InlineData(false, true, false)]
	public void AssertEqual_ActualExcessProperties_EnforcesConfiguredPolicy(bool testDisallowExcess, bool testHasExcess, bool expectedFailure)
	{
		//--- Arrange ---------------------------------------------------------
		FDTC testExpected	= new() { Name = "Test" };
		FDTC testActual		= testHasExcess
			? new FourthDummyTestClass { Name = "Test" }
			: new FDTC { Name = "Test" };

		//--- Act -------------------------------------------------------------
		Exception? testException = Record.Exception(
			() => CompareHelper.AssertEqual(testExpected, testActual, TestConsole, testDisallowExcess));

		//--- Assert ----------------------------------------------------------
		if (expectedFailure)
		{
			EmptyException exception = Assert.IsType<EmptyException>(testException);
			Assert.Contains(nameof(FourthDummyTestClass.Extra), exception.Message);
		}
		else
		{
			Assert.Null(testException);
		}
	}

	[Theory]
	[InlineData(true, null, null)]
	[InlineData(true, "", "")]
	[InlineData(true, "Test", "Test")]

	[InlineData(false, "Test", "Different")]
	[InlineData(false, "Test", null)]
	[InlineData(false, null, "Test")]
	public void CompareTestHelper_SimpleProperties(bool expectedEquality, string? testStringA, string? testStringB)
	{
		//--- ARRANGE ---------------------------------------------------------
		FDTC obj1 = new() { Name = testStringA };
		FDTC obj2 = new() { Name = testStringB };

		//--- ACT & ASSERT ----------------------------------------------------
		Exception? exception = Record.Exception(
			() => CompareHelper.AssertEqual(obj1, obj2, TestConsole));

		if (expectedEquality)
		{
			Assert.Null(exception);
			TestConsole.WriteLine("[ ✔️ PASSED] Objects are equal as expected.");
		}
		else
		{
			EqualException ex = Assert.IsType<EqualException>(exception);
			Assert.Contains("Values differ", ex.Message);
			TestConsole.WriteLine($"[ ✔️ PASSED] Expected [{ex.GetType().Name}] was thrown for unequal objects.");
		}
	}

	[Theory]
	[MemberData(nameof(IntegerEnumerableTestData))]
	public void CompareTestHelper_EnumerableIntegerProperties(bool expectedEquality, IEnumerable<int>? testDataA, IEnumerable<int>? testDataB)
	{
		//--- ARRANGE ---------------------------------------------------------
		SecondDummyTestClass obj1 = new() { Numbers = testDataA };
		SecondDummyTestClass obj2 = new() { Numbers = testDataB };

		TestConsole.WriteLine($"Test data A Length: [{testDataA?.Count().ToString() ?? "<null>"}]");
		TestConsole.WriteLine($"Test data B Length: [{testDataB?.Count().ToString() ?? "<null>"}]");
		TestConsole.WriteLine($"Expected Equality:  [{expectedEquality}]");
		TestConsole.WriteLine("");

		//--- ACT & ASSERT ----------------------------------------------------
		Exception? ex = Record.Exception(
			() => CompareHelper.AssertEqual(obj1, obj2, TestConsole));

		if (expectedEquality)
		{
			Assert.Null(ex);
			TestConsole.WriteLine("[ ✔️ PASSED] Objects are equal as expected.");
		}
		else
		{
			_ = Assert.IsType<EqualException>(ex);
			Assert.Contains("Collections differ", ex.Message);
			TestConsole.WriteLine($"[ ✔️ PASSED] Expected [{ex.GetType().Name}] was thrown for unequal objects.");
		}
	}

	[Theory]
	[MemberData(nameof(ObjectEnumerableTestData))]
	public void CompareTestHelper_EnumerableObjectProperties(bool expectedEquality, IEnumerable<object>? testDataA, IEnumerable<object>? testDataB)
	{
		//--- ARRANGE ---------------------------------------------------------
		ThirdDummyTestClass obj1 = new() { Objects = testDataA };
		ThirdDummyTestClass obj2 = new() { Objects = testDataB };

		TestConsole.WriteLine($"Test data A Length: [{testDataA?.Count().ToString() ?? "<null>"}]");
		TestConsole.WriteLine($"Test data B Length: [{testDataB?.Count().ToString() ?? "<null>"}]");
		TestConsole.WriteLine($"Expected Equality:  [{expectedEquality}]");
		TestConsole.WriteLine("");

		//--- ACT & ASSERT ----------------------------------------------------
		Exception? ex = Record.Exception(
			() => CompareHelper.AssertEqual(obj1, obj2, TestConsole));

		if (expectedEquality)
		{
			Assert.Null(ex);
			TestConsole.WriteLine("[ ✔️ PASSED] Objects are equal as expected.");
		}
		else
		{
			_ = Assert.IsType<EqualException>(ex);
			TestConsole.WriteLine($"[ ✔️ PASSED] Expected [{ex.GetType().Name}] was thrown for unequal objects.");
		}
	}

	[Theory]
	[InlineData(true, null, null)]
	[InlineData(true, "", "")]
	[InlineData(true, "Test", "Test")]

	[InlineData(false, "Test", "Different")]
	[InlineData(false, "Test", null)]
	[InlineData(false, null, "Test")]
	public void CompareTestHelper_AssertCompletelyUnequal_SimpleProperties(bool expectedInequality, string? testStringA, string? testStringB)
	{
		//--- ARRANGE ---------------------------------------------------------
		FDTC obj1 = new() { Name = testStringA };
		FDTC obj2 = new() { Name = testStringB };

		//--- ACT & ASSERT ----------------------------------------------------
		Exception? exception = Record.Exception(
			() => CompareHelper.AssertCompletelyUnequal(obj1, obj2, TestConsole));

		if (!expectedInequality)
		{
			Assert.Null(exception);
			TestConsole.WriteLine("[ ✔️ PASSED] Objects are unequal as expected.");
		}
		else
		{
			NotEqualException ex = Assert.IsType<NotEqualException>(exception);
			TestConsole.WriteLine($"[ ✔️ PASSED] Expected [{ex.GetType().Name}] was thrown for equal objects.");
		}
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void CompareTestHelper_AssertCompletelyUnequal_WhenEitherObjectIsNull_ThrowsNotNullException(bool expectedIsNull)
	{
		object? expected = expectedIsNull ? null : new FDTC();
		object? actual = expectedIsNull ? new FDTC() : null;

		_ = Assert.Throws<NotNullException>(
			() => CompareHelper.AssertCompletelyUnequal(expected, actual, TestConsole));
	}

	#endregion Test Methods
}
