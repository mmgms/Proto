using Godot;
using System;
using MapGenerator3D;

public partial class TestProcGen3d : Node3D
{
	
	Map map;
	public override void _Ready()
	{
		var seed = -284409592;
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
		}
		
	}

	public override void _PhysicsProcess(double delta)
	{
		draw();
	}

}
