using Godot;
using System;

public partial class DisguiseScene : Node3D
{
	[Export]
	public RigidBody3D rigidBody3D;

	[Export]
	public Interactable3D interactable3D;

	public CharacterScene.DisguiseType disguiseType;

	public bool destroyed;

	public void setup(Vector3 position, CharacterScene.DisguiseType disguiseType)
	{
		this.Position = position;
		rigidBody3D.Position = position;
		this.disguiseType = disguiseType;
		interactable3D.SetEnabled(true);
	}

	public override void _PhysicsProcess(double delta)
	{
		this.GlobalTransform = rigidBody3D.GlobalTransform;
	}

}
