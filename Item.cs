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
ProximityMine,
RemoteMine,
RemoteMineController,
AllyBrick,
HealthPills,
SpeedPills,
SoldierBoots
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
	public bool canBeUsed;

	[Export]
	public bool canAim;
	[Export]
	public PackedScene packedScene;
	[Export]
	public bool isGun;
	[Export]
	public bool isIllegal;
	[Export]
	public Gun gunInfo;
	[Export]
	public bool isPerk;

	[Export]
	public float shopCost = 10 ;

}
