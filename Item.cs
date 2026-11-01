using Godot;

public enum ItemId {None, RegularArrow, RopeArrow, Knife, NoiseArrow, MossArrow, Brick, Gun } 
public enum ItemType {None, Projectile, Melee}

public class ItemSlot
{
	public Item item;
	public int stackedAmount;
} 

[GlobalClass]
public partial class Item: Resource
{
	[Export]
	public ItemId id;
	
	[Export]
	public ItemType type;
	[Export]
	public bool canBeStacked;
	[Export]
	public bool canBeThrown;
	[Export]
	public bool canAim;
	[Export]
	public PackedScene packedScene;
}