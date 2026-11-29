using Godot;
using System;
using System.Threading.Tasks;

public partial class ProjectileScene : Node3D
{
	[Export]
	public CharacterBody3D characterBody3D;
	[Export]
	public RigidBody3D rigidBody3D;


	[Export]
	public Interactable3D interactable3D;

	private ProjectileComponent3D projectileComponent3D;
	public bool enabled;
	public bool destroyed;
	public Node3D scene;
	public int id;
	public int controlledSceneId;
	public Vector3 lastHitboxPosition;
	public void setup(int id, Vector3 position, Vector3 velocity, Node3D scene, Func<String, Vector3> getSceneScale,
		Action<Vector3, Vector3> onStaticCollide, Action<HitBox3D> onHitBoxCollide, int controlledSceneId=-1)
	{
		this.id = id;
		this.controlledSceneId = controlledSceneId;
		AddChild(scene);
		this.scene = scene;
		var sceneScale = getSceneScale(scene.SceneFilePath);
		this.scene.Scale = sceneScale;

		var overrideCollisionScenes = GenericUtils.NodeUtilities.FindChildren(scene, (x) => x is CollisionShape3D);
		if (overrideCollisionScenes.Count > 0)
		{
			var shape3d = (overrideCollisionScenes[0] as CollisionShape3D).Shape;
			var ownCollsionShapes =  GenericUtils.NodeUtilities.FindChildren(this, (x) => x is CollisionShape3D);
			ownCollsionShapes.ForEach ((x) => {
				(x as CollisionShape3D).Shape = shape3d;
				(x as CollisionShape3D).Transform = (overrideCollisionScenes[0] as Node3D).Transform;
				(x as CollisionShape3D).Scale = sceneScale;
			});
		}
		this.GlobalPosition = position;
		if (!velocity.IsZeroApprox())
		{
			LookAt(position + velocity, null, true);
		}
	
		characterBody3D.TopLevel = true;
		rigidBody3D.TopLevel = true;
		rigidBody3D.Freeze = true;

		characterBody3D.GlobalPosition = position;
		projectileComponent3D = new ProjectileComponent3D(characterBody3D, Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer, 0.15f, true, velocity, 10);

		projectileComponent3D.SetGravityUpdateCallback(Definitions.Physics.gravity);
		projectileComponent3D.HitStatic += (b, p, n) => onStaticCollide(p, n);
		projectileComponent3D.HitHitbox += (a, p) => 
		{
			lastHitboxPosition = p;
			onHitBoxCollide(a as HitBox3D);
		};
		//projectileComponent3D.LifetimeOver += (p) => this.QueueFree();
		_ = enableCollisionShapeAsync();
		interactable3D.SetEnabled(false);

	}

	public async Task enableCollisionShapeAsync()
	{
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		(characterBody3D.GetChild(0) as CollisionShape3D).Disabled = false;
		enabled = true;
	}


	public Vector3 getTipPosition()
	{
		return this.Position - this.GlobalBasis.Z * 0.5f; 
	}

	public Vector3 getTailPosition()
	{
		return this.Position + this.GlobalBasis.Z * 0.5f; 
	}

	public bool isRigidBody;
	public void setAsRigidBody()
	{
		rigidBody3D.GlobalTransform = this.GlobalTransform;
		rigidBody3D.Freeze = false;
		//rigidBody3D.LinearVelocity = characterBody3D.Velocity;
		isRigidBody = true;
	}

	private bool isFollowingNode;
	private Node3D nodeToFollow;
	private Transform3D nodeToFollowOffset;
	public void setAsFollowNode(Node3D nodeToFollow)
	{
		GlobalPosition = lastHitboxPosition;
		isFollowingNode = true;
		this.nodeToFollow = nodeToFollow;
		nodeToFollowOffset = nodeToFollow.GlobalTransform.AffineInverse() * this.GlobalTransform;
	}

	public async Task snapToSurfaceAsync(Vector3 position, Vector3 normal)
	{
		this.GlobalPosition = position;
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		this.LookAt(position - normal * 2);
	}

	private float proximityRange;
	private Action<HitBox3D> actionOnDetected;
	private bool isDetectingProximity;
	public void setAsProximityDetector(float range, Action<HitBox3D> actionOnDetected)
	{
		this.proximityRange = range;
		this.actionOnDetected = actionOnDetected;
		isDetectingProximity = true;
	}

	public void process(float delta)
	{
		if (!enabled)
		{
			if (isDetectingProximity)
			{
				var from = this.GlobalPosition + this.GlobalBasis.Z * 0.1f; 
				var to = from + this.GlobalBasis.Z * proximityRange;
	
				var res = PhysicsUtils.Queries.CheckAreaRaycastAvoidStatic3D(this.GetWorld3D().DirectSpaceState, Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer, 
					from, to);
				if (res != null)
				{
					actionOnDetected(res as HitBox3D);
				}
			}

			if (isFollowingNode)
			{
				this.GlobalTransform = nodeToFollow.GlobalTransform * nodeToFollowOffset;
				return;
			}
			return;
		}
		if (isRigidBody)
		{
			this.GlobalTransform = rigidBody3D.GlobalTransform;	
			return;
		}
		projectileComponent3D.Move(delta);
		characterBody3D.LookAt(characterBody3D.Position + characterBody3D.Velocity, null, true);
		this.Position = characterBody3D.Position;
		this.GlobalBasis = characterBody3D.GlobalBasis;

	}
}
