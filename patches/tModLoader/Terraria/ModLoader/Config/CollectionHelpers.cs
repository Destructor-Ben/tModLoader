using System;
using System.Collections;
using System.Collections.Generic;

namespace Terraria.ModLoader.Config;

public static class CollectionHelpers
{
	public static bool IsSupportedCollection(object obj) => IsSupportedCollection(obj.GetType());

	public static bool IsSupportedCollection(Type type)
	{
		if (type.IsArray)
			return true;

		if (type.IsGenericType) {
			var genericTypeDef = type.GetGenericTypeDefinition();
			if (genericTypeDef == typeof(List<>) || genericTypeDef == typeof(Dictionary<,>) || genericTypeDef == typeof(HashSet<>))
				return true;
		}

		return false;
	}

	public static IEnumerable<ConfigField> GetConfigFields(ConfigField parent)
	{

	}

	public static object Create(Type type)
	{

	}

	public static void Clear(object collection)
	{
		if (collection is IList list) {
			list.Clear();
			return;
		}

		if (collection is IDictionary dict) {
			dict.Clear();
			return;
		}

		var collectionType = collection.GetType();
		if (collectionType.IsGenericType && collectionType.GetGenericTypeDefinition() == typeof(HashSet<>)) {
			return
		}

		throw
	}

	public static object GetAt(object collection, int index)
	{

	}

	public static bool SetAt(object collection, int index, object value)
	{

	}

	public static void RemoveAt(object collection, int index)
	{
		if (collection is IList list) {
			list.RemoveAt(index);
		}
		else if (collection is IDictionary dict) {
			object value = GetAt(collection, index);
			object key = value.GetType().GetProperty("Key")?.GetValue(value) ?? throw new Exception("");
			dict.Remove(key);
		}
		else if (collection.GetType().IsGenericType && collection.GetType().GetGenericTypeDefinition() == typeof(HashSet<>)) {

		}

		var parentType = parentValue.GetType();
		if (parentType.IsGenericType && parentType.GetGenericTypeDefinition() == typeof(HashSet<>)) {
			var currentValue = Value;
			parentType.GetMethod("Remove").Invoke(parentValue, [currentValue]);
		}
	}

	// TODO: how will the below interact with indices

	public static void AddExistingItem(object collection, object item)
	{

	}

	public static object AddNewItem(object collection)
	{

	}
}
