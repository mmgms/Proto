using Godot;
using System;

public partial class MossScene : Node3D
{
	private float timePassed;
	private float lifetime;
	private Action lifetimeOverAction;

	public bool destroyed;
	public void setup(Vector3 position, float lifetime, Action lifetimeOverAction)
	{
		this.GlobalPosition = position;
		this.lifetime = lifetime;
		this.lifetimeOverAction = lifetimeOverAction;
	}

	public void process(float delta)
	{
		timePassed += delta;
		if (timePassed > lifetime)
		{
			lifetimeOverAction();
		}
	}
}
