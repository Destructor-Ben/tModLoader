using System;
using System.Reflection;

namespace Terraria.ModLoader.Config.UI;

public class PropertyFieldWrapper
{
	private readonly FieldInfo fieldInfo;
	private readonly PropertyInfo propertyInfo;

	public bool IsField => fieldInfo != null;
	public bool IsProperty => propertyInfo != null;
	public bool CanRead => fieldInfo != null || propertyInfo.CanRead;
	public bool CanWrite => fieldInfo != null || propertyInfo.CanWrite;
	public MemberInfo MemberInfo => fieldInfo ?? (MemberInfo)propertyInfo;
	public string Name => fieldInfo?.Name ?? propertyInfo.Name;
	public Type Type => fieldInfo?.FieldType ?? propertyInfo.PropertyType;
	public bool IsFieldOfAnEnum => Type.IsEnum && (fieldInfo?.DeclaringType?.IsEnum ?? false);

	public PropertyFieldWrapper(FieldInfo fieldInfo)
	{
		this.fieldInfo = fieldInfo;
	}

	public PropertyFieldWrapper(PropertyInfo propertyInfo)
	{
		this.propertyInfo = propertyInfo;
	}

	public object GetValue(object obj)
	{
		if (fieldInfo != null)
			return fieldInfo.GetValue(obj);

		if (CanRead)
			return propertyInfo.GetValue(obj, null);

		throw new InvalidOperationException("tModLoader does not support read-only properties in configs");
	}

	public void SetValue(object obj, object value)
	{
		if (fieldInfo != null)
			fieldInfo.SetValue(obj, value);
		else if (propertyInfo.CanWrite)
			propertyInfo.SetValue(obj, value, null);
	}
}
