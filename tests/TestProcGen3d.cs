using Godot;
using System;
using MapGenerator3D;

public partial class TestProcGen3d : Node3D
{
	[Export]
	public Camera3D camera3D;
	Map map;
	public override void _Ready()
	{
		camera3D.Position = Vector3.Up * 10;
		camera3D.RotateX(-Mathf.Pi/2);

		var seed = -284409592;
		seed = 924928453;
		//seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");

		map = new Map();
		MapDefinitionsTests3D.test(random, map, null);
		return;
	}
	private void draw()
	{
		if (map == null || map.currentSol == null)
		{
			return;
		}
		// DrawString(font, new Vector2(-1, -1) * 100, map.currentStep.ToString(), HorizontalAlignment.Left, -1, 64);
		foreach (var room in map.currentSol.rooms)
		{
			var aabb = room.getAABB();
			DebugDraw3D.DrawAabb(aabb);
			DebugDraw3D.DrawGizmo(room.getTransform3D(), null, false);
		}
		
	}

	public override void _PhysicsProcess(double delta)
	{
		draw();
	}

}
