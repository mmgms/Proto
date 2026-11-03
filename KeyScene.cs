using Godot;
using System;

public partial class KeyScene : Node3D
{
	
	[Export]
	public RigidBody3D rigidBody3D;
	[Export]
	public Interactable3D interactable3D;

	public Definitions.KeyId keyId;
	public void setup(Vector3 position, Definitions.KeyId keyId)
	{
		this.keyId = keyId;
		this.GlobalPosition = position;
		this.rigidBody3D.TopLevel = true;
	}

	public override void _PhysicsProcess(double delta)
	{
		this.GlobalTransform = rigidBody3D.GlobalTransform;
	}

}
