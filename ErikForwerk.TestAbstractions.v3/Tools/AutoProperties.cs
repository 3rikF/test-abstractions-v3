using System.Collections;
using System.Reflection;

//-----------------------------------------------------------------------------------------------------------------------------------------
namespace ErikForwerk.TestAbstractions.v3.Tools;

//-----------------------------------------------------------------------------------------------------------------------------------------
public sealed class AutoProperties(Random? rand = null)
{
	//-----------------------------------------------------------------------------------------------------------------
	#region Fields

	private const int DEFAULT_RAND_SEED = 0;
	private const int MaxDifferentCollectionLength = 10000;

	private Random _rand = rand ?? new Random(DEFAULT_RAND_SEED);

	#endregion Fields

	//-----------------------------------------------------------------------------------------------------------------
	#region Random Helper Methods

	public void ResetRandom(int seed = DEFAULT_RAND_SEED)
		=> _rand = new Random(seed);

	public DateTime GenerateDateTime()
		=> new (_rand.NextInt64(DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks));

	public Guid GenerateGuid()
	{
		byte[] randGuidData = new byte[16];
		_rand.NextBytes(randGuidData);

		return new Guid(randGuidData);
	}

	public string GenerateString()
		=> GenerateGuid().ToString();

	public TEnum GetRandomEnum<TEnum>(params TEnum[] except) where TEnum : Enum
		=> (TEnum)GetRandomEnum(typeof(TEnum), [.. except.Cast<object>()]);

	public object GetRandomEnum(Type enumType, params object?[] except)
	{
		Enum[] allowedValues = Enum
			.GetValues(enumType)
			.Cast<Enum>()
			.Distinct()
			.Where(e => !except.Contains(e))
			.ToArray();

		if (allowedValues.Length == 0)
			throw new InvalidOperationException($"There is no from [{string.Join("], [", except)}] different enum-value available [{enumType.Name}].");

		return allowedValues
			.ElementAt(_rand.Next(0, allowedValues.Length));
	}

	#endregion Random Helper Methods

	//-----------------------------------------------------------------------------------------------------------------
	#region Auto Property Methods

	public T GenerateClassInstance<T>() where T : new()
		=> (T)GenerateClassInstance(typeof(T));

	/// <summary>Creates an instance whose properties differ recursively from the reference.</summary>
	/// <remarks>Nullable values are toggled. Non-empty collections retain their length and each corresponding element differs.</remarks>
	public T GenerateDifferentFrom<T>(T reference) where T : class
		=> GenerateDifferentFrom(reference, ignoreReadOnlyProperties: false);

	/// <summary>Creates an instance whose properties differ recursively from the reference.</summary>
	/// <param name="ignoreReadOnlyProperties">When <see langword="true"/>, properties without a public setter are ignored.</param>
	/// <remarks>Nullable values are toggled. Non-empty collections retain their length and each corresponding element differs.</remarks>
	public T GenerateDifferentFrom<T>(T reference, bool ignoreReadOnlyProperties) where T : class
	{
		ArgumentNullException.ThrowIfNull(reference);

		Type type = reference.GetType();

		return (T)GenerateDifferentValue(type, reference, type.Name, new HashSet<object>(ReferenceEqualityComparer.Instance), [], ignoreReadOnlyProperties)!;
	}

	private object? GenerateDifferentValue(Type type, object? reference, string path, HashSet<object> activeObjects, HashSet<Type> activeNullTypes, bool ignoreReadOnlyProperties)
	{
		Type? nullableType = Nullable.GetUnderlyingType(type);
		if (nullableType is not null)
			return reference is null
				? GenerateDifferentValue(nullableType, null, path, activeObjects, activeNullTypes, ignoreReadOnlyProperties)
				: null;

		if (type == typeof(string))
		{
			string result = GenerateString();
			return result.Equals(reference)
				? result + "-different"
				: result;
		}

		if (type == typeof(bool))
			return reference is bool value
				? !value
				: false;

		if (type.IsEnum)
		{
			if (Enum.GetValues(type).Cast<object>().All(e => e.Equals(reference)))
				throw new InvalidOperationException($"No different value is available for enum [{type.Name}] at [{path}].");

			return GetRandomEnum(type, reference);
		}

		if (type == typeof(Uri))
		{
			string uri = $"https://example.com/{GenerateString()}";
			Uri result = new(uri);
			return result.Equals(reference)
				? new Uri(uri + "-different")
				: result;
		}

		if (IsRandomValueType(type))
			return GenerateDifferentRandomValue(type, reference);

		if (type.IsArray || IsSupportedCollection(type))
			return GenerateDifferentCollection(type, reference, path, activeObjects, activeNullTypes, ignoreReadOnlyProperties);

		if (reference is not null && (type == typeof(object) || type.IsInterface || type.IsAbstract || type != reference.GetType()))
			return GenerateDifferentValue(reference.GetType(), reference, path, activeObjects, activeNullTypes, ignoreReadOnlyProperties);

		if (!type.IsClass || type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null)
			throw new NotSupportedException($"Type [{type.Name}] at [{path}] cannot be constructed with a public parameterless constructor.");

		bool addedNullType = reference is null && activeNullTypes.Add(type);
		if (reference is null && !addedNullType)
			throw new InvalidOperationException($"Cannot populate recursive null type [{type.Name}] at [{path}].");

		object source = reference ?? Activator.CreateInstance(type)!;
		if (!activeObjects.Add(source))
			throw new InvalidOperationException($"A reference cycle was found at [{path}].");

		try
		{
			object result = Activator.CreateInstance(type)!;
			foreach (PropertyInfo prop in GetDifferentProperties(type, path, ignoreReadOnlyProperties))
			{
				string propertyPath = $"{path}.{prop.Name}";
				object? value = GenerateDifferentValue(prop.PropertyType, prop.GetValue(source), propertyPath, activeObjects, activeNullTypes, ignoreReadOnlyProperties);
				object? original = prop.GetValue(source);
				prop.SetValue(result, value);

if (IsSameValue(original, prop.GetValue(result)))
					throw new InvalidOperationException($"Property [{propertyPath}] did not change after setting a different value; its setter may be ignored.");
			}

			return result;
		}
		finally
		{
			_ = activeObjects.Remove(source);
			if (addedNullType)
				_ = activeNullTypes.Remove(type);
		}
	}

	private static bool IsComparableValue(Type type)
	{
		Type leafType = Nullable.GetUnderlyingType(type) ?? type;

		return leafType == typeof(string) || leafType == typeof(bool) || leafType == typeof(Uri) || leafType.IsEnum
			|| IsRandomValueType(leafType) || leafType.IsArray || IsSupportedCollection(leafType);
	}

	private static bool IsSameValue(object? original, object? actual)
		=> original is IEnumerable originalItems and not string && actual is IEnumerable actualItems and not string
			? originalItems.Cast<object?>().SequenceEqual(actualItems.Cast<object?>())
			: Equals(original, actual);

	private object GenerateDifferentCollection(Type type, object? reference, string path, HashSet<object> activeObjects, HashSet<Type> activeNullTypes, bool ignoreReadOnlyProperties)
	{
		if (type.IsArray && !type.IsSZArray)
			throw new NotSupportedException($"Only single-dimensional zero-based arrays are supported at [{path}].");

		Type elementType = type.IsArray
			? type.GetElementType()!
			: type.GetGenericArguments()[0];

		if (reference is not null && !activeObjects.Add(reference))
			throw new InvalidOperationException($"A reference cycle was found at [{path}].");

		try
		{
			List<object?> values = reference is IEnumerable enumerable
				? ReadCollection(enumerable, path)
				: [];

			Array result = Array.CreateInstance(elementType, Math.Max(1, values.Count));
			for (int i = 0; i < result.Length; i++)
			{
				object? original = values.ElementAtOrDefault(i);
				result.SetValue(GenerateDifferentValue(elementType, original, $"{path}[{i}]", activeObjects, activeNullTypes, ignoreReadOnlyProperties), i);
			}

			return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)
				? Activator.CreateInstance(type, result)!
				: result;
		}
		finally
		{
			if (reference is not null)
				_ = activeObjects.Remove(reference);
		}
	}

	private static bool IsSupportedCollection(Type type)
		=> type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
			|| type.GetGenericTypeDefinition() == typeof(ICollection<>)
			|| type.GetGenericTypeDefinition() == typeof(List<>));

	private static List<object?> ReadCollection(IEnumerable collection, string path)
	{
		List<object?> values = [];
		foreach (object? item in collection)
		{
			if (values.Count == MaxDifferentCollectionLength)
				throw new NotSupportedException($"Collection at [{path}] exceeds [{MaxDifferentCollectionLength}] elements.");

			values.Add(item);
		}

		return values;
	}

	private static bool IsRandomValueType(Type type)
		=> type == typeof(float) || type == typeof(double) || type == typeof(decimal)
			|| type == typeof(ulong) || type == typeof(long) || type == typeof(uint) || type == typeof(int)
			|| type == typeof(ushort) || type == typeof(short) || type == typeof(byte) || type == typeof(sbyte)
			|| type == typeof(char) || type == typeof(DateTime) || type == typeof(DateTimeOffset)
			|| type == typeof(DateOnly) || type == typeof(TimeOnly) || type == typeof(Guid);

	private object GenerateDifferentRandomValue(Type type, object? reference)
	{
		for (int i = 0; i < 16; i++)
		{
			object value = type == typeof(DateTimeOffset)
				? new DateTimeOffset(GenerateDateTime(), TimeSpan.Zero)
				: GenerateSingleValue(type);

			if (!value.Equals(reference))
				return value;
		}

		object fallback = type == typeof(DateTimeOffset)
			? DateTimeOffset.MinValue
			: Activator.CreateInstance(type)!;
		if (!fallback.Equals(reference))
			return fallback;

		return type switch
		{
			Type t when t == typeof(float)			=> 1f,
			Type t when t == typeof(double)			=> 1d,
			Type t when t == typeof(decimal)		=> 1m,
			Type t when t == typeof(ulong)			=> 1UL,
			Type t when t == typeof(long)			=> 1L,
			Type t when t == typeof(uint)			=> 1U,
			Type t when t == typeof(int)			=> 1,
			Type t when t == typeof(ushort)			=> (ushort)1,
			Type t when t == typeof(short)			=> (short)1,
			Type t when t == typeof(byte)			=> (byte)1,
			Type t when t == typeof(sbyte)			=> (sbyte)1,
			Type t when t == typeof(char)			=> (char)1,
			Type t when t == typeof(DateTime)		=> DateTime.MinValue.AddTicks(1),
			Type t when t == typeof(DateTimeOffset)	=> DateTimeOffset.MinValue.AddTicks(1),
			Type t when t == typeof(DateOnly)		=> DateOnly.MinValue.AddDays(1),
			Type t when t == typeof(TimeOnly)		=> TimeOnly.MinValue.Add(TimeSpan.FromTicks(1)),
			Type t when t == typeof(Guid)			=> new Guid("00000000-0000-0000-0000-000000000001"),
			_ => throw new NotSupportedException($"Type [{type.Name}] is not supported.")
		};
	}

	private static PropertyInfo[] GetDifferentProperties(Type type, string path, bool ignoreReadOnlyProperties)
	{
		PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
		foreach (PropertyInfo prop in properties)
		{
			if (prop.GetIndexParameters().Length != 0 || prop.GetMethod is not { IsPublic: true })
				throw new NotSupportedException($"Property [{path}.{prop.Name}] must be a readable and writable non-indexed property.");

			if (prop.SetMethod is not { IsPublic: true } && !ignoreReadOnlyProperties)
				throw new NotSupportedException($"Property [{path}.{prop.Name}] must be a readable and writable non-indexed property.");
		}

		return ignoreReadOnlyProperties
			? [.. properties.Where(prop => prop.SetMethod is { IsPublic: true })]
			: properties;
	}

	public object GenerateClassInstance(Type type)
	{
		ArgumentNullException.ThrowIfNull(type);

		//---special / uncooperative class types ---
		if (type == typeof(Uri))
		{
			return new Uri($"https://example.com/{GenerateString()}");
		}

		//--- check if the type is a class and has a parameterless constructor ---
		else if (!type.IsClass || type.GetConstructor(Type.EmptyTypes) is null)
			throw new ArgumentException($"Type [{type.Name}] must be a class with a parameterless constructor.", nameof(type));

		else
		{
			object obj = Activator.CreateInstance(type)!;
			SetProperties(obj);

			return obj;
		}
	}

	public void SetProperties<T>(T target, params string[] exceptProperties)
	{
		ArgumentNullException.ThrowIfNull(target);

		PropertyInfo[] properties				=target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
		HashSet<string> excludedPropertyNames	= [.. exceptProperties];

		foreach (PropertyInfo prop in properties)
		{
			Type propertyType = prop.PropertyType;

			if (excludedPropertyNames.Contains(prop.Name) || !prop.CanWrite)
				continue;


			//--- check for nullable ------------------------------------------
			if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
				propertyType = propertyType.GetGenericArguments()[0];

			//--- check for ye olde array -------------------------------------
			if (propertyType.IsArray)
			{
				Type elementType	= propertyType.GetElementType()!;
				prop.SetValue(target, GenerateArray(elementType, 10));
			}

			//--- check for IEnumerables --------------------------------------
			else if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
			{
				Type elementType = propertyType.GetGenericArguments()[0];
				prop.SetValue(target, GenerateArray(elementType, 10));
			}

			else if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(ICollection<>))
			{
				Type elementType = propertyType.GetGenericArguments()[0];
				prop.SetValue(target, GenerateArray(elementType, 10));
			}

			else if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(List<>))
			{
				Type elementType = propertyType.GetGenericArguments()[0];

				Type genericListType = typeof(List<>).MakeGenericType(elementType);
				object? genericList = Activator.CreateInstance(genericListType, GenerateArray(elementType, 10));
				prop.SetValue(target, genericList);
			}

			//--- else single values or class instances ------------------------
			else
				prop.SetValue(target, GenerateSingleValue(propertyType));
		}
	}

	public TElement[] GenerateArray<TElement> (int length)
		=> [.. GenerateArray(typeof(TElement), length, length).Cast<TElement>()];

	public TElement[] GenerateArray<TElement> (int minLength, int maxLength = -1)
		=> [.. GenerateArray(typeof(TElement), minLength, maxLength).Cast<TElement>()];

	public Array GenerateArray(Type elementType, int length)
		=> GenerateArray(elementType, length, length);

	public Array GenerateArray(Type elementType, int minLength, int maxLength)
	{
		ArgumentNullException.ThrowIfNull(elementType);
		ArgumentOutOfRangeException.ThrowIfNegative(minLength);
		ArgumentOutOfRangeException.ThrowIfNegative(maxLength);
		ArgumentOutOfRangeException.ThrowIfNegative(maxLength-minLength);

		int length		= _rand.Next(minLength, maxLength);
		Array result	= Array.CreateInstance(elementType, length);

		for (int i = 0; i < result.Length; i++)
			result.SetValue(GenerateSingleValue(elementType), i);

		return result;
	}

	private object GenerateSingleValue(Type elementType)
		=> elementType switch
	{
		Type t when t == typeof(string)			=> GenerateString(),

		Type t when t == typeof(float)			=> (float)_rand.NextDouble(),
		Type t when t == typeof(double)			=> _rand.NextDouble(),
		Type t when t == typeof(decimal)		=> new decimal(_rand.NextDouble()),

		Type t when t == typeof(ulong)			=> (ulong)_rand.Next(),
		Type t when t == typeof(long)			=> (long)_rand.Next(),
		Type t when t == typeof(uint)			=> (uint)_rand.Next(),
		Type t when t == typeof(int)			=> _rand.Next(int.MinValue, int.MaxValue),
		Type t when t == typeof(ushort)			=> (ushort)_rand.Next(ushort.MaxValue),
		Type t when t == typeof(short)			=> (short)_rand.Next(short.MinValue, short.MaxValue),
		Type t when t == typeof(byte)			=> (byte)_rand.Next(byte.MaxValue),
		Type t when t == typeof(sbyte)			=> (sbyte)_rand.Next(sbyte.MinValue, sbyte.MaxValue),

		Type t when t == typeof(char)			=> (char)_rand.Next(byte.MaxValue),
		Type t when t == typeof(bool)			=> _rand.Next(0, 2) == 1,

		Type t when t == typeof(DateTime)		=> GenerateDateTime(),
		Type t when t == typeof(DateTimeOffset)	=> new DateTimeOffset(_rand.NextInt64(DateTimeOffset.MinValue.Ticks, DateTimeOffset.MaxValue.Ticks), TimeSpan.FromHours(_rand.Next(-12, 12))),

		Type t when t == typeof(DateOnly)		=> DateOnly.FromDateTime(GenerateDateTime()),
		Type t when t == typeof(TimeOnly)		=> TimeOnly.FromDateTime(GenerateDateTime()),
		Type t when t == typeof(Guid)			=> GenerateGuid(),
		//Type t when t == typeof(CancellationToken) => new CancellationToken(),
		//Type t when t == typeof(CancellationTokenSource) => new CancellationTokenSource(),
		//Type t when t == typeof(Task)			=> Task.CompletedTask,

		{ IsEnum: true }	=> GetRandomEnum(elementType, GetDefaultEnumValue(elementType)),
		{ IsClass: true }	=> GenerateClassInstance(elementType),

		_					=> throw new NotSupportedException($"Type [{elementType.Name}] is not supported.")
	};

	private static object GetDefaultEnumValue(Type enumType)
	{
		//--- get the first value of the enum ---
		Array values = Enum.GetValues(enumType);
		return values.GetValue(0)!;
	}

	#endregion Auto Property Methods
}
