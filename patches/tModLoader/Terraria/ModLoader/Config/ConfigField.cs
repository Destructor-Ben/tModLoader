using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Terraria.ModLoader.Config.UI;

namespace Terraria.ModLoader.Config;

/// <summary>
/// Refers to a specific field in <see cref="ModConfig"/>.
/// <br/><br/> Supports nested objects and collection.
/// </summary>
// TODO: docs (a lot will be needed to make it clear how this works) (its basically just recursion in GetValue to handle parent collection/object, and recursion in everything for collections)
// Old explanation:
// Since Parent is also a ConfigField, this allows for Value.get to
// propagate upwards back to the original config, so if any new reference
// types are created and assigned to any mod config fields, then config
// elements won't have to be refreshed since they won't be referencing an
// old object. It also probably helps with struct fields to not have their
// values fall out sync with mutations from UI.
public class ConfigField
{
	/// <summary>
	/// The <see cref="ModConfig"/> this <see cref="ConfigField"/> belongs to.
	/// </summary>
	public ModConfig Config { get; }
	/// <summary>
	/// The parent <see cref="ConfigField"/> that this <see cref="ConfigField"/> belongs to.
	/// </summary>
	public ConfigField Parent { get; }
	/// <summary>
	/// The field or property in an object containing this <see cref="ConfigField"/>.
	/// <br/><br/> For data in collections, this refers to the field or property containing the collection.
	/// <br/><br/> Will be <see langword="null"/> if this is a <see cref="ModConfig"/>. The value of this config can be accessed through <see cref="Config"/>.
	/// </summary>
	public PropertyFieldWrapper Member { get; }
	// TODO: needs more thought for when refreshUI is implemented:
	// - consider removing element 2 (iron ore) when element 3 (copper ore) is expanded
	// - we don't want element 3 to suddenly change any of it's UI state
	// TODO: to resolve above, we could adjust the indices of all elements on removal to ensure their contents don't change
	/// <summary>
	/// If this <see cref="ConfigField"/> is in a collection, refers to the index of this in <see cref="Parent"/>.
	/// <br/><br/> Is -1 if this <see cref="ConfigField"/> is not in a collection. See also: <seealso cref="InCollection"/>.
	/// </summary>
	public int Index { get; }

	public object Value { get => GetValue(); set => SetValue(value); }
	public bool InCollection => Index != -1;

	// TODO: needs more thought to handle dictionary keys + nested collections
	/// <summary>
	/// The type of <see cref="Value"/> as declared by the field or property declaring this <see cref="ConfigField"/>.
	/// <br/><br/> This is not the same as <c>Value.GetType()</c>.
	/// </summary>
	public Type ValueDeclaredType { get; } = null;

	public ConfigField(ModConfig config, PropertyFieldWrapper member, ConfigField parent, int index = -1)
	{
		Config = config;
		Member = member;
		Parent = parent;
		Index = index;

		ValueDeclaredType = GetValueDeclaredType();
	}

	private Type GetValueDeclaredType()
	{
		if (!InCollection)
			return Member.Type;

		if (type.IsArray)
			return Member.Type.GetElementType();

		if (type.IsGenericType) {
			var genericTypeDef = Member.Type.GetGenericTypeDefinition();

			if (genericTypeDef == typeof(Dictionary<,>)) {
				var keyType = type.GetGenericArguments()[0];
				var valueType = type.GetGenericArguments()[1];
				return typeof(KeyValuePair<,>).MakeGenericType(keyType, valueType);
			}

			if (genericTypeDef == typeof(HashSet<>) || genericTypeDef == typeof(List<>))
				return type.GetGenericArguments()[0];
		}

		throw new Exception($"Unsupported type in ConfigField: {Member.Type.FullName}");
	}

	public T GetAttribute<T>() where T : Attribute
	{
		var dataType = ValueDeclaredType;
		// TODO: how to handle attributes for TKey in dictionaries?
		if (dataType.IsGenericType && dataType.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
			dataType = dataType.GenericTypeArguments[1]; // TValue

		return (T)(Attribute.GetCustomAttribute(Member.MemberInfo, typeof(T)) // [Attr] public MyClass Field; OR [Attr] public List<MyClass> Field;
		        ?? Attribute.GetCustomAttribute(dataType, typeof(T), true)); // [Attr] MyClass;
	}

	private object GetValue()
	{
		object parentValue = Parent?.Value;
		if (!InCollection)
			return Member.GetValue(parentValue ?? Config);

		if (parentValue is null)
			throw new NullReferenceException("Null parent for collection item in ConfigField");

		if (parentValue is IList list)
			return list[Index];

		var parentType = parentValue.GetType();
		if (parentType.IsGenericType) {
			var genericTypeDef = parentType.GetGenericTypeDefinition();
			// Dictionaries should return a KeyValuePair<Key, Value> to allow editing both (rather than just the Key)
			if (genericTypeDef == typeof(Dictionary<,>) || genericTypeDef == typeof(HashSet<>)) {
				var enumerator = ((IEnumerable)parentValue).GetEnumerator();
				for (int i = 0; i < Index; i++) {
					enumerator.MoveNext();
				}

				return enumerator.Current;
			}
		}

		throw new Exception($"Unsupported type in ConfigField: {parentType.FullName}");
	}

	private void SetValue(object value)
	{
		object parentValue = Parent?.Value;
		if (!InCollection) {
			Member.SetValue(parentValue ?? Config, value);
			return;
		}

		if (parentValue is null)
			throw new NullReferenceException("Null parent for collection item in ConfigField");

		if (parentValue is IList list)
			list[Index] = value;

		var parentType = parentValue.GetType();
		if (parentType.IsGenericType) {
			var genericTypeDef = parentType.GetGenericTypeDefinition();
			if (genericTypeDef == typeof(Dictionary<,>)) {
				// TOGO: destruct value as key + value, and put bo
				if (value.GetType().Get)
				var (key, val) = (null, null);
				CollectionHelpers.RemoveItem(parentValue, Value);
				parentType.GetMethod("Add").Invoke(parentValue, [key, val]);
			}
			else if (genericTypeDef == typeof(HashSet<>)) {
				CollectionHelpers.RemoveItem(parentValue, Value);
				parentType.GetMethod("Add").Invoke(parentValue, [value]);
			}
		}

		throw new Exception($"Unsupported type in ConfigField: {parentType.FullName}");
	}

}
