using Godot;
using System;

public partial class RopeScene : Node3D
{
	[Export]
	public Interactable3D interactable3D;

	public bool destroyed;

	public void setup(Vector3 position)
	{
		this.Position = position;
	}

	public Vector3 getTop()
	{
		return this.GlobalPosition;
	}

	public Vector3 getBottom()
	{
		return this.GlobalPosition + Vector3.Down * 4;
	}
}
