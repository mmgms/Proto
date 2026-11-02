using System;
using Godot;

public enum ItemId {
None, 
// change npc state
Knife,
Arrow, 
Brick, 
// change world
GrapplingHook, 
MossSeeds, 
// change behaviour
FireCracker, 
// Guns
Thrower,
Bow 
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
