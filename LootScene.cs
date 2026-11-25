using System;
using Godot;

public partial class LootScene: Node3D
{
	
	[Export]
	public RigidBody3D rigidBody3D;

	[Export]
	public Interactable3D interactable3D;

	public float moneyValue;

	public bool destroyed;

	public void setup(Vector3 position, float moneyValue)
	{
		this.Position = position;
		rigidBody3D.TopLevel = true;
		rigidBody3D.Position = position;

		this.moneyValue = moneyValue;
		interactable3D.SetEnabled(true);
	}

	public override void _PhysicsProcess(double delta)
	{
		this.GlobalTransform = rigidBody3D.GlobalTransform;
	}
}