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
	private LimitedSizeInventory<CharacterScene.ItemSlot> limitedSizeInventory;
	private Func<List<int>> getSelectedSlots;
	private Func<ItemId, Texture2D> getItemIconTexture;

	public void setup(LimitedSizeInventory<CharacterScene.ItemSlot> limitedSizeInventory, Func<List<int>> getSelectedSlots, Func<ItemId, Texture2D> getItemIconTexture)
	{
		this.getSelectedSlots = getSelectedSlots;
		this.getItemIconTexture = getItemIconTexture;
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
			var itemslot = limitedSizeInventory.getItem(i);
			if (isUsed)
			{
				instance.setup(itemslot.item.id.ToString(), 
					getItemIconTexture(itemslot.item.id),
					limitedSizeInventory.getStackAmountPerSlot(i), selectedSlots.Contains(i), itemslot.item.canBeStacked);
			}
			else
			{
				instance.setup("", null, -1, selectedSlots.Contains(i), false);
			}
		}
	}
}
