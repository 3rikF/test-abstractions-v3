
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using Xunit;

//-----------------------------------------------------------------------------------------------------------------------------------------
namespace ErikForwerk.TestAbstractions.v3.Tools;

//-----------------------------------------------------------------------------------------------------------------------------------------
public static class CompareHelper
{
	//-----------------------------------------------------------------------------------------------------------------
	private delegate void PropertyAssertDelegate(string propertyName, object? expectedValue, object? actualValue);

	//-----------------------------------------------------------------------------------------------------------------
	#region Helper Methods

	private static void AssertProperties([NotNull]object? expected, [NotNull]object? actual, PropertyAssertDelegate assertLogic)
	{
		//--- tests are pointless if the objects are the same instance --------
		Assert.NotNull(expected);
		Assert.NotNull(actual);

		Assert.False(ReferenceEquals(expected, actual));

		//--- compare all properties via reflection -----------------------
		PropertyInfo[] properties = expected
			.GetType()
			.GetProperties(BindingFlags.Public | BindingFlags.Instance);

		foreach (PropertyInfo prop in properties)
		{
			object? expectedValue	= prop.GetValue(expected);
			object? actualValue		= prop.GetValue(actual);

			//--- if its an IEnumerable, compare the elements ------------------
			if (expectedValue is IEnumerable<object?> expectedEnumeration && actualValue is IEnumerable<object?> actualEnumeration)
				assertLogic(prop.Name, expectedEnumeration, actualEnumeration);

			//--- if its an array, compare the elements -----------------------
			else if (prop.PropertyType.IsArray && expectedValue is Array expectedArray && actualValue is Array actualArray)
				assertLogic(prop.Name, expectedArray, actualArray);

			else
				assertLogic(prop.Name, expectedValue, actualValue);
		}
	}

	public static void AssertEqual(object? expected, object? actual, ITestOutputHelper testOutput, bool disallowActualExcessProperties = false)
	{
		if (expected is null && actual is null)
		{
			testOutput.WriteLine($"[✔ Both objects are null]");
			return;
		}

		//---------------------------------------------------------------------
		AssertProperties(
			expected
			, actual
			, (propertyName, a, b) =>
			{
				testOutput.WriteLine($"[{propertyName}]");
				Assert.Equal(a, b);
				testOutput.WriteLine($"[✔ '{a}' == '{b}']");
				testOutput.WriteLine(string.Empty);
			});

		//---------------------------------------------------------------------
		if (disallowActualExcessProperties)
		{
			PropertyInfo[] excessProperties = actual
				.GetType()
				.GetProperties(BindingFlags.Public | BindingFlags.Instance)
				.Except(expected
					.GetType()
					.GetProperties(BindingFlags.Public | BindingFlags.Instance))
				.ToArray();

			if (excessProperties.Length > 0)
			{
				testOutput.WriteLine($"✖ [{nameof(actual)}] contains the following excess properties compared to [{nameof(expected)}]:");

				foreach (var prop in excessProperties)
					testOutput.WriteLine($"  - {prop.Name}");
			}

			Assert.Empty(excessProperties);
		}
	}

	public static void AssertCompletelyUnequal(object? expected, object? actual, ITestOutputHelper testOutput)
	{
		if (expected is null || actual is null)
			Assert.Fail("One of the objects is null, cannot assert completely unequal.");

		AssertProperties(
			expected
			, actual
			, (propertyName, a, b) =>
			{
				testOutput.WriteLine($"[{propertyName}]");
				Assert.NotEqual(a, b);
				testOutput.WriteLine($"[✔ '{a}' != '{b}']");
				testOutput.WriteLine(string.Empty);
			});
	}

	#endregion Helper Methods
}
