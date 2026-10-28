using Godot;
using System;
using System.Threading.Tasks;

public partial class ProjectileScene : Node3D
{
	[Export]
	public CharacterBody3D characterBody3D;

	private ProjectileComponent3D projectileComponent3D;
	public bool enabled = true;
	public bool destroyed;
	public void setup(Vector3 position, Vector3 velocity, Node3D scene, Action<Vector3, Vector3> onStaticCollide, Action<HitBox3D> onHitBoxCollide)
	{
		AddChild(scene);
		this.GlobalPosition = position;
		characterBody3D.TopLevel = true;
		characterBody3D.GlobalPosition = position;
		projectileComponent3D = new ProjectileComponent3D(characterBody3D, Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer, 0.1f, true, velocity, 10);

		projectileComponent3D.HitStatic += (b, p, n) => onStaticCollide(p, n);
		projectileComponent3D.HitHitbox += (a, p) => onHitBoxCollide(a as HitBox3D);
		//projectileComponent3D.LifetimeOver += (p) => this.QueueFree();
		_ = enableCollisionShapeAsync();

	}

	public async Task enableCollisionShapeAsync()
	{
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		(characterBody3D.GetChild(0) as CollisionShape3D).Disabled = false;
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
