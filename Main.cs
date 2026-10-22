using Godot;
using System;
using System.Linq;

public partial class Main : Node3D
{
	

	[Export]
	public CharacterScene playerCharacterScene;

	[Export]
	public Node3D cameraYaw;

	[Export]
	public RichTextLabel debugLabel;
	[Export]
	public Node3D ladderBlocksParent;

	[Export]
	public Node3D solidBlocksParent;


	private FPSCameraController3D fPSCameraController3D;
	private PlayerController playerController;
	private float detectObstacleOffset = 0.7f;

	private World world;

	public override void _Ready()
	{
		Engine.MaxFps = 60;

		Input.MouseMode = Input.MouseModeEnum.Captured;

		
		this.fPSCameraController3D = new FPSCameraController3D(
			cameraYaw.GetChild(0).GetChild(0) as Camera3D, 
			cameraYaw.GetChild(0) as Node3D, cameraYaw).SetMouseInputCallback();
		
		world = new World();
		foreach (var child in ladderBlocksParent.GetChildren())
		{
			var ladderBlock = child as Node3D;
			var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(ladderBlock.GlobalPosition, Vector3.One);
			world.setTile(gridIdx, new Tile{isLadder= true});
		}

		foreach (var child in solidBlocksParent.GetChildren())
		{
			var csg = child as CsgBox3D;
			foreach (int x in Enumerable.Range(0, (int)csg.Size.X))
			{
				foreach (int y in Enumerable.Range(0, (int)csg.Size.Y))
				{
					foreach (int z in Enumerable.Range(0, (int)csg.Size.Z))
					{
						
						var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(csg.GlobalPosition - csg.Size/2 + new Vector3(x, y, z) + Vector3.One / 2, Vector3.One);
						var pos = MathUtils.Funtions.GetCenteredPositionFromGridIdx(gridIdx, Vector3.One);
						DebugDraw3D.DrawBox(pos, Quaternion.Identity, Vector3.One *1.1f, Colors.Red, true, 10);
						GD.Print(pos);
						world.setTile(gridIdx, new Tile{type = Tile.Type.Solid});
					}
				}
			}
		}
		
		
		playerCharacterScene.setup(() => getClimbInfo(playerCharacterScene), () => getIsInLadderTile(playerCharacterScene.Position), isFacingObstacle, getDirectionIntoLadder);
		playerController = new PlayerController(playerCharacterScene, cameraYaw );

		
	}

	public Vector3 getDirectionIntoLadder(Vector3 positionInLadderTile)
	{
		var gridIdx = MathUtils.Funtions.GetGridIdxFromPos(positionInLadderTile, Vector3.One);
		var solidIdx = MathUtils.Funtions.getNeighbours4XZ(gridIdx).First((x) => world.getTile(x).type == Tile.Type.Solid);	
		return MathUtils.Funtions.GetCenteredPositionFromGridIdx(gridIdx, Vector3.One).DirectionTo(MathUtils.Funtions.GetCenteredPositionFromGridIdx(solidIdx, Vector3.One));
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

		DebugDraw3D.DrawLine(headPosition, targetPosition, Colors.Red, 5);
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
		DebugDraw3D.DrawSphere(info.endPostition, 0.05f, Colors.Red, 5);

		return info;
	}

	public bool isFacingObstacle(Vector3 from, Vector3 direction)
	{
		var res = PhysicsUtils.Queries.CheckStaticRaycastCollision3D(this.GetWorld3D().DirectSpaceState, 0b1, from, from + direction * detectObstacleOffset);
		return res != null;
	}

	public override void _PhysicsProcess(double delta)
	{

		fPSCameraController3D.updateCamera((float)delta);
		playerController.process((float)delta);
		playerCharacterScene.process((float)delta);
		cameraYaw.GlobalPosition = playerCharacterScene.getHeadPosition();


		debugLabel.Text = playerCharacterScene.movementHsm.getDebugString();
	}

	public override void _UnhandledInput(InputEvent e)
	{

		if (e.IsActionPressed("ui_cancel"))
		{
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
		fPSCameraController3D.handleInput(e);
		playerController.handleInput(e);
	}




}
