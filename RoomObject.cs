using System;
using Godot;

public enum RoomObjectId
{
None,
MetalDetector,
Loot,
ShopCounter, 
Stairs,
Obstacle
}


[GlobalClass]
public partial class RoomObject: Resource
{
	[Export]
	public RoomObjectId id;
	[Export]
	public String name;
	[Export]
	public Material material;	
	[Export]
	public Vector2I size;	
	public int height;
}