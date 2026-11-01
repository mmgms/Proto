using Godot;
using Inventories;
using System;
using System.Linq;

public partial class InventoryUi : PanelContainer
{
	[Export]
	public HBoxContainer container;
	[Export]
	public PackedScene itemSlotUi;
	private LimitedSizeInventory<Item> limitedSizeInventory;
	private Func<int> getSelectedSlot;

	public void setup(LimitedSizeInventory<Item> limitedSizeInventory, Func<int> getSelectedSlot)
	{
		this.getSelectedSlot = getSelectedSlot;
		foreach (var child in container.GetChildren())
		{
			child.QueueFree();
		}

		foreach (var i in Enumerable.Range(0, limitedSizeInventory.getCapacity()))
		{
			var instance = itemSlotUi.Instantiate() as InventorySlotUi;
			container.AddChild(instance);
		}
		this.limitedSizeInventory = limitedSizeInventory;
		limitedSizeInventory.OnInventoryChagend += update;
		update();
	}

	public void update()
	{
		var selectedSlot = getSelectedSlot();
		foreach (var i in Enumerable.Range(0, limitedSizeInventory.getCapacity()))
		{
			var instance = container.GetChild(i) as InventorySlotUi;
			var isUsed = limitedSizeInventory.isSlotUsed(i);
			var item = limitedSizeInventory.getItem(i);
			if (isUsed)
			{
				instance.setup(item.id.ToString(), limitedSizeInventory.getStackAmountPerSlot(i), i==selectedSlot, item.canBeStacked);
			}
			else
			{
				instance.setup("", -1, i == selectedSlot, false);
			}
		}
	}
}
