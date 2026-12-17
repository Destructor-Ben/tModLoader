using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Terraria.ModLoader.Config.UI;

namespace Terraria.ModLoader.Config;

public static class ObjectHelpers
{
	public static object CreateInstance(Type type)
	{
		if (type == typeof(string))
			return "";

		return Activator.CreateInstance(type, true);
	}

	public static bool ObjectEquals(object a, object b)
	{
		if (ReferenceEquals(a, b))
			return true;

		if (a == null || b == null)
			return false;

		if (a is IEnumerable enumerableA && b is IEnumerable enumerableB && enumerableA is not string && enumerableB is not string)
			return EnumerableEquals(enumerableA, enumerableB);

		return a.Equals(b);
	}

	public static bool EnumerableEquals(IEnumerable a, IEnumerable b)
	{
		IEnumerator enumeratorA = a.GetEnumerator();
		IEnumerator enumeratorB = b.GetEnumerator();
		bool hasNextA = enumeratorA.MoveNext();
		bool hasNextB = enumeratorB.MoveNext();
		while (hasNextA && hasNextB) {
			if (!ObjectEquals(enumeratorA.Current, enumeratorB.Current))
				return false;

			hasNextA = enumeratorA.MoveNext();
			hasNextB = enumeratorB.MoveNext();
		}

		return !hasNextA && !hasNextB;
	}

	public static IEnumerable<PropertyFieldWrapper> GetFieldsAndProperties(object item) => GetFieldsAndProperties(item.GetType());

	public static IEnumerable<PropertyFieldWrapper> GetFieldsAndProperties(Type type)
	{
		PropertyInfo[] properties = type.GetProperties(
			BindingFlags.Public |
			BindingFlags.Instance);

		FieldInfo[] fields = type.GetFields(
			BindingFlags.Public |
			BindingFlags.Instance);

		return fields.Select(x => new PropertyFieldWrapper(x)).Concat(properties.Select(x => new PropertyFieldWrapper(x)));
	}

	public static IEnumerable<ConfigField> GetConfigFields(ConfigField parent)
	{
		if (CollectionHelpers.IsSupportedCollection(parent.Value.GetType()))
			return CollectionHelpers.GetConfigFields(parent);

		var fields = new List<ConfigField>();

		foreach (var variable in GetFieldsAndProperties(parent.Value)) {
			if (Attribute.IsDefined(variable.MemberInfo, typeof(JsonIgnoreAttribute)) && !Attribute.IsDefined(variable.MemberInfo, typeof(ShowDespiteJsonIgnoreAttribute)))
				continue;

			fields.Add(new ConfigField(parent.Config, variable, parent));
		}

		return fields;
	}
}
