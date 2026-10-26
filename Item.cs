using Godot;

public enum ItemId {None, RegularArrow, RopeArrow, } 

public class ItemSlot
{
	public Item item;
	public int stackedAmount;
} 

[GlobalClass]
public partial class Item: Resource
{
	[Export]
	public ItemId itemId;
	[Export]
	public bool canBeStacked;
	[Export]
	public PackedScene packedScene;
}