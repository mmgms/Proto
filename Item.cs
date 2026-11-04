using System;
using Godot;

public enum ItemId {
None, 

Knife,
Arrow, 
Brick, 

GrapplingHook, 
MossSeeds, 

FireCracker, 

Thrower,
Bow ,

Granade,

ProximityMine
} 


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
	public String name;
	
	[Export]
	public bool canBeStacked;
	[Export]
	public bool canBeThrown;
	[Export]
	public bool canAim;
	[Export]
	public PackedScene packedScene;
	[Export]
	public bool isGun;
	[Export]
	public Gun gunInfo;

}
