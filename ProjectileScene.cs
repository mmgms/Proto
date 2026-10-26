using Godot;
using System;

public partial class ProjectileScene : Node3D
{
	[Export]
	public CharacterBody3D characterBody3D;

	private ProjectileComponent3D projectileComponent3D;
	public bool enabled = true;
	public bool destroyed;
	public void setup(Vector3 position, Vector3 velocity, Node3D scene, Action<Vector3> onStaticCollide, Action<HitBox3D> onHitBoxCollide)
	{
		characterBody3D.TopLevel = true;
		AddChild(scene);
		this.Position = position;
		characterBody3D.Position = position;
		projectileComponent3D = new ProjectileComponent3D(characterBody3D, Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer, 0.1f, true, velocity, 10);

		projectileComponent3D.HitStatic += (b, p, n) => onStaticCollide(p);
		projectileComponent3D.HitHitbox += (a, p) => onHitBoxCollide(a as HitBox3D);
		//projectileComponent3D.LifetimeOver += (p) => this.QueueFree();

	}


	public Vector3 getTipPosition()
	{
		return this.Position - this.GlobalBasis.Z * 0.5f; 
	}

	public Vector3 getTailPosition()
	{
		return this.Position + this.GlobalBasis.Z * 0.5f; 
	}

	public void process(float delta)
	{
		projectileComponent3D.Move(delta);
		characterBody3D.LookAt(characterBody3D.Position + characterBody3D.Velocity);
		this.Position = characterBody3D.Position;
		this.GlobalBasis = characterBody3D.GlobalBasis;

	}
}
