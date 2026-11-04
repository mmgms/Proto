using Godot;
using System;

public partial class ExplosionScene : Node3D
{
	[Export]
	public GpuParticles3D gpuParticles3D;
	[Export]
	public AudioStreamPlayer3D audioStreamPlayer3D;
	
	public void setup(Vector3 position, float range)
	{
		this.GlobalPosition = position;
		gpuParticles3D.Emitting = true;
		audioStreamPlayer3D.Play();
		audioStreamPlayer3D.Finished += () => QueueFree();
	}
}
