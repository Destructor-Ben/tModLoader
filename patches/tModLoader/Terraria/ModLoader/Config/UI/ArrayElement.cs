using System;

namespace Terraria.ModLoader.Config.UI;

internal class ArrayElement : CollectionElement
{
	protected override bool CanAdd => false;

	protected override void AddItem()
	{
		throw new NotImplementedException();
	}

	protected override void ClearCollection()
	{
		throw new NotImplementedException();
	}

	protected override void InitializeCollection()
	{
		throw new NotImplementedException();
	}

	protected override void NullCollection()
	{
		throw new NotImplementedException();
	}

	protected override void PrepareTypes()
	{ }

	protected override void SetupList()
	{
		DataList.Clear();

		int top = 0;
		foreach (var field in ObjectHelpers.GetConfigFields(Field)) {
			ConfigManager.CurrentConfigUI.WrapIt(DataList, field, ref top);
		}
	}
}
