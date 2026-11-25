using Godot;
using System;
using DataStructures;
using System.Collections.Generic;
using System.Threading.Tasks;
using MapGenerator;

public partial class TestProcGen : Node2D
{
	Map map;
	RoomPlacementPartialSolution currentSolution;
	public override void _Ready()
	{
		var seed = -284409592;
		//seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");

		map = new Map();
		MapDefinitionsTests.test(random, map, null);
		return;

	}

	private Vector2 tileSize = Vector2.One * 16;
	private Font font = new SystemFont();
	public override void _Draw()
	{
		if (map == null || map.currentSol == null)
		{
			return;
		}
		DrawString(font, new Vector2(-1, -1) * 100, map.currentStep.ToString(), HorizontalAlignment.Left, -1, 64);
		foreach (var room in map.currentSol.rooms)
		{
			var rect = room.getRect();
			var tl = rect.Position;
			var size = rect.Size * tileSize;
			var tl1 = MathUtils.Functions.GetCenteredPositionFromGridIdx(tl, tileSize) -  Vector2.One * tileSize /2;
			var rect1 = new Rect2(tl1, size );
			DrawRect(rect1, Colors.Red, false, 2, false);
			DrawString(font, rect1.Position, room.roomType.debugChar);
		}
		
	}

	public override void _PhysicsProcess(double delta)
	{
		QueueRedraw();
	}


	public override void _UnhandledInput(InputEvent e)
	{
		if (e.IsActionPressed("advance_algorithm"))
		{
			
		}
	}


}
