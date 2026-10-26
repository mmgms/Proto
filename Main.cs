using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Main : Node3D
{

	[Export]
	public Node3D cameraYaw;

	[Export]
	public RichTextLabel debugLabel;
	
	[Export]
	public Label labelInteractionHint;
	[Export]
	public Node3D ladderBlocksParent;

	[Export]
	public Node3D solidBlocksParent;

	[Export]
	public Node3D charactersParent;

	[Export]
	public Node3D projectileParent;

	[Export]
	public Node3D ropeParent;

	[Export]
	public PackedScene projectileScene;
	[Export]
	public PackedScene ropeScene;
	[Export]
	public AudioStreamPlayer audioStreamPlayer;

	[Export]
	public AudioStream grassFootstep;
	[Export]
	public AudioStream woodFootstep;
	[Export]
	public AudioStream stoneFootstep;
	[Export]
	public AudioStream metalFootStep;

	[Export]
	public Godot.Collections.Array<Item> allItems;
	[Export]
	public InventoryUi inventoryUi;

	[Export]
	public PackedScene characterScene;

	[Export]
	public PackedScene characterModelScene;
	[Export]
	public PackedScene viewModelScene;

	public CharacterScene playerCharacterScene;

	private Node3D viewModel;

	private FPSCameraController3D fPSCameraController3D;
	private PlayerController playerController;
	private float detectObstacleOffset = 0.7f;

	private float projectileSpeed = 6;

	private List<ProjectileScene> projectiles;

	private List<AiController> aiControllers;
	private List<CharacterScene> characters;

	private World world;

	private AiController aiToDebug;

	public override void _Ready()
	{
		Engine.MaxFps = 60;

		Input.MouseMode = Input.MouseModeEnum.Captured;

		labelInteractionHint.Hide();

		characters = [];

		
		this.fPSCameraController3D = new FPSCameraController3D(
			cameraYaw.GetChild(0).GetChild(0) as Camera3D, 
			cameraYaw.GetChild(0) as Node3D, cameraYaw).SetMouseInputCallback();

		viewModel = viewModelScene.Instantiate() as Node3D;
		getCamera().AddChild(viewModel);

		world = new World();
		foreach (var child in ladderBlocksParent.GetChildren())
		{
			var ladderBlock = child as Node3D;
			var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(ladderBlock.GlobalPosition, Vector3.One);
			world.setTile(gridIdx, new Tile{isLadder= true, facingDirection = -ladderBlock.GlobalBasis.Z});
		}

		foreach (var child in solidBlocksParent.GetChildren())
		{
			var csg = child as CsgBox3D;
			var material = Tile.Material.None;
			if (csg.Material.ResourcePath.Contains("wood"))
			{
				material = Tile.Material.Wood;
			}
			else if (csg.Material.ResourcePath.Contains("grass"))
			{
				material = Tile.Material.Grass;
			}

			else if (csg.Material.ResourcePath.Contains("metal"))
			{
				material = Tile.Material.Metal;
			}
			else if (csg.Material.ResourcePath.Contains("stone"))
			{
				material = Tile.Material.Stone;
			}
			
			foreach (int x in Enumerable.Range(0, (int)csg.Size.X))
			{
				foreach (int y in Enumerable.Range(0, (int)csg.Size.Y))
				{
					foreach (int z in Enumerable.Range(0, (int)csg.Size.Z))
					{
						
						var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(csg.GlobalPosition - csg.Size/2 + new Vector3(x, y, z) + Vector3.One / 2, Vector3.One);
						var pos = MathUtils.Funtions.GetCenteredPositionFromGridIdx(gridIdx, Vector3.One);
						//DebugDraw3D.DrawBox(pos, Quaternion.Identity, Vector3.One *1.1f, Colors.Red, true, 10);
						//GD.Print(pos);
						world.setTile(gridIdx, new Tile{type = Tile.Type.Solid, material = material});
					}
				}
			}
		}
		
		
		playerCharacterScene = spawnCharacter(new Transform3D(Basis.Identity, Vector3.Zero), true);

		playerCharacterScene.inventory.addItem(allItems.FirstOrDefault((x) => x.itemId == ItemId.RopeArrow), 0, 3);
		playerCharacterScene.inventory.addItem(allItems.FirstOrDefault((x) => x.itemId == ItemId.RegularArrow), 1, 3);

		playerController = new PlayerController(playerCharacterScene, cameraYaw );

		characters.Add(playerCharacterScene);

		aiControllers = [];

		var transform = new Transform3D(Basis.Identity, Vector3.Zero + Vector3.Forward * 3).LookingAt(Vector3.Zero);
		var aiCharacter = spawnCharacter(transform, false);

		characters.Add(aiCharacter);

		var aiController = new AiController(aiCharacter, (x) => x == playerCharacterScene, getPath);
		aiControllers.Add(aiController);

		aiToDebug = aiController;

		projectiles = [];

		inventoryUi.setup(playerCharacterScene.inventory, () => playerCharacterScene.currentSelectedSlot);
		playerCharacterScene.OnInventorySlotChaged += () => inventoryUi.update();
	}

	public CharacterScene spawnCharacter(Transform3D transform, bool isPlayer)
	{
		var instance = characterScene.Instantiate() as CharacterScene;
		charactersParent.AddChild(instance);
		var characterModelInstance = isPlayer ? null : characterModelScene.Instantiate() as Node3D;

		instance.setup(
			transform,
			characterModelInstance,
			isPlayer ? CharacterScene.MovementMode.Player : CharacterScene.MovementMode.Npc,
			() => getClimbInfo(playerCharacterScene), 
			() => getIsInLadderTile(playerCharacterScene.Position), 
			isFacingObstacle, getDirectionIntoLadder, 
			(i, p, d) => spawnProjectile(playerCharacterScene, i, p, d));
		
		return instance;
	}

	public Vector3 getDirectionIntoLadder(Vector3 positionInLadderTile)
	{
		var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(positionInLadderTile, Vector3.One);
		return  -world.getTile(gridIdx).facingDirection;
	}

	public bool getIsInLadderTile(Vector3 position)
	{
		var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(position, Vector3.One);
		return world.getTile(gridIdx).isLadder;
	}

	public CharacterScene.ClimbInfo getClimbInfo(CharacterScene characterScene)
	{
		var info = new CharacterScene.ClimbInfo();
		var direction = characterScene.getHeading();
		var headPosition = characterScene.getHeadPosition();
		var targetPosition = headPosition+direction*detectObstacleOffset;

		var res = PhysicsUtils.Queries.CheckStaticRaycastCollision3D(this.GetWorld3D().DirectSpaceState, 0b1, headPosition, targetPosition);
		if (res == null)
		{
			info.canClimb = false;
			return info;
		}
		info.canClimb = true;
		var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(targetPosition, Vector3.One);
		var emptyIdx = gridIdx + Vector3I.Up;
		info.endPostition = MathUtils.Funtions.GetCenteredPositionFromGridIdx(emptyIdx, Vector3.One)+Vector3.Down * 0.5f;

		return info;
	}

	public bool isFacingObstacle(Vector3 from, Vector3 direction)
	{
		var res = PhysicsUtils.Queries.CheckStaticRaycastCollision3D(this.GetWorld3D().DirectSpaceState, 0b1, from, from + direction * detectObstacleOffset);
		return res != null;
	}

	public void spawnProjectile(CharacterScene character, Item item, Vector3 position, Vector3 direction)
	{
		switch (item.itemId)
		{
			case ItemId.RegularArrow:
			{
				var visual = item.packedScene.Instantiate() as Node3D;
				spawnRegularArrowProjectile(position, direction, visual, character.hitBox);
				break;
			}
			case ItemId.RopeArrow:
			{
				var visual = item.packedScene.Instantiate() as Node3D;
				spawnRopeArroWProjectile(position, direction, visual);
				break;
			}
		}	
	}

	public void spawnRegularArrowProjectile(Vector3 position, Vector3 direction, Node3D scene, HitBox3D ownHitbox)
	{
		var instance = projectileScene.Instantiate() as ProjectileScene;
		projectileParent.AddChild(instance);
		instance.setup(position, direction * projectileSpeed, 
			scene,
			(pos) => instance.enabled = false,
			(hb) =>
			{
				if (hb == ownHitbox)
				{
					return;
				}
				instance.enabled = false;
				instance.destroyed = true;
				hb.Hit(new Definitions.DamageInfo{damage = 10});

			}
		);
		projectiles.Add(instance);
	}

	public void spawnRopeArroWProjectile(Vector3 position, Vector3 direction, Node3D scene)
	{
		var instance = projectileScene.Instantiate() as ProjectileScene;
		projectileParent.AddChild(instance);
		instance.setup(position, direction * projectileSpeed,
			scene,
			(pos) => {
				instance.enabled = false;
				var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(pos, Vector3.One);
				var p = MathUtils.Funtions.GetCenteredPositionFromGridIdx(gridIdx, Vector3.One);
				//DebugDraw3D.DrawSphere(p, 0.5f, null, 1);
				if (world.getTile(gridIdx).material != Tile.Material.Wood)
				{
					return;
				}
				spawnRope(instance.getTailPosition());
			},
			(hb) => instance.destroyed = true);
		projectiles.Add(instance);
	}

	private RopeScene lastRopeScene;
	public void spawnRope(Vector3 position)
	{
		var instance = ropeScene.Instantiate() as RopeScene;
		ropeParent.AddChild(instance);
		instance.setup(position);
		instance.interactable3D.InteractorClose += (data) => {
			lastRopeScene = instance;
			labelInteractionHint.Show();
		};
		instance.interactable3D.InteractorAway += () => {
			lastRopeScene = null;
			labelInteractionHint.Hide();
		};
	}

	private Camera3D getCamera()
	{
		return cameraYaw.GetChild(0).GetChild(0) as Camera3D;
	}

	private IEnumerable<Vector3> getPath(Vector3 from, Vector3 to)
	{
		var fromIdx = MathUtils.Funtions.GetGridIdxFromPos(from, Vector3.One);
		var toIdx = MathUtils.Funtions.GetGridIdxFromPos(to, Vector3.One);
		var path = GenericUtils.GraphSearchUtils.AStar(fromIdx, toIdx, 
			(x) => getNeighBourTiles(x).Where((x) => x.DistanceTo(fromIdx) < 10), 
			EqualityComparer<Vector3I>.Default, (a, b) => a.DistanceTo(b), (a, b) => a.DistanceTo(b), null, true );
		return path.Select((x) => MathUtils.Funtions.GetCenteredPositionFromGridIdx(x, Vector3.One) + Vector3.Down * 0.5f);
	}

	private IEnumerable<Vector3I> getNeighBourTiles(Vector3I from)
	{
		return MathUtils.Funtions.getNeighbours8XZAvoidCorners(from, (x) => world.getTile(x).type == Tile.Type.Solid)
				.Where((x) => world.getTile(x + Vector3I.Down).type == Tile.Type.Solid);
	}



	public override void _PhysicsProcess(double delta)
	{
		process((float)delta);
	}

	private void process(float delta)
	{
		fPSCameraController3D.updateCamera(delta);
		playerController.process(delta);

		characters.ForEach((x) => x.process(delta));

		playerCharacterScene.setDesiredAimDirection(-getCamera().GlobalBasis.Z);
		cameraYaw.GlobalPosition = playerCharacterScene.getHeadPosition();

		playFootsteps(delta);

		// debugLabel.Text = playerCharacterScene.movementHsm.getDebugString();
		debugLabel.Text = aiToDebug.modeHsm.getDebugString();

		projectiles.ForEach((x) =>
		{
			if (!x.enabled)
			{
				return;
			}
			x.process(delta);
			if (x.destroyed)
			{
				x.QueueFree();
				return;
			}
		});
		
		projectiles.RemoveAll((x) => x.destroyed);

		aiControllers.ForEach((x) => x.process(delta));
		
	}

	private float timeSinceLastFoostep;
	private float footstepCooldown = 0.5f;
	public void playFootsteps(float delta)
	{
		if (playerCharacterScene.characterBody3D.Velocity.IsZeroApprox() || !playerCharacterScene.characterBody3D.IsOnFloor())
		{
			return;
		}
		timeSinceLastFoostep += delta;
		if(timeSinceLastFoostep > footstepCooldown)
		{
			timeSinceLastFoostep = 0;
			var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(playerCharacterScene.Position, Vector3.One);
	
			var blockUnder = world.getTile(gridIdx + Vector3I.Down);
			if(blockUnder.type == Tile.Type.Free || blockUnder.material == Tile.Material.None)
			{

				return;
			}

			switch (blockUnder.material)
			{
				case Tile.Material.Grass:
					playStream(grassFootstep);
					break;
				case Tile.Material.Stone:
					playStream(stoneFootstep);
					break;
				case Tile.Material.Wood:
					playStream(woodFootstep);
					break;
				case Tile.Material.Metal:
					playStream(metalFootStep);
					break;
				
				default:
					break;
			}

		}
	}

	private void playStream(AudioStream stream)
	{
		audioStreamPlayer.Stream = stream;
		audioStreamPlayer.Play();
	}

	public override void _UnhandledInput(InputEvent e)
	{

		if (e.IsActionPressed("ui_cancel"))
		{
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
		if (e.IsActionPressed("shoot"))
		{
			playerCharacterScene.requestShoot();
		}
		if (e.IsActionPressed("interact"))
		{
			if (lastRopeScene != null)
			{
				playerCharacterScene.requestClimbRope(lastRopeScene.getTop(), lastRopeScene.getBottom());
			}
		}
		fPSCameraController3D.handleInput(e);
		playerController.handleInput(e);
	}

	




}
