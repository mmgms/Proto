using System;
using Godot;

public enum RoomObjectId
{
None,
MetalDetector
}


[GlobalClass]
public partial class RoomObject: Resource
{
	[Export]
	public RoomObjectId id;
	[Export]
	public String name;	
	[Export]
	public Vector2I size;	
}