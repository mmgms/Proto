using Godot;
using Inventories;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class InventoryUi : PanelContainer
{
	[Export]
	public HBoxContainer container;
	[Export]
	public PackedScene itemSlotUi;
	private LimitedSizeInventory<Item> limitedSizeInventory;
	private Func<List<int>> getSelectedSlots;

	public void setup(LimitedSizeInventory<Item> limitedSizeInventory, Func<List<int>> getSelectedSlots)
	{
		this.getSelectedSlots = getSelectedSlots;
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
		var selectedSlots = getSelectedSlots();
		foreach (var i in Enumerable.Range(0, limitedSizeInventory.getCapacity()))
		{
			var instance = container.GetChild(i) as InventorySlotUi;
			var isUsed = limitedSizeInventory.isSlotUsed(i);
			var item = limitedSizeInventory.getItem(i);
			if (isUsed)
			{
				instance.setup(item.id.ToString(), limitedSizeInventory.getStackAmountPerSlot(i), selectedSlots.Contains(i), item.canBeStacked);
			}
			else
			{
				instance.setup("", -1, selectedSlots.Contains(i), false);
			}
		}
	}
}
