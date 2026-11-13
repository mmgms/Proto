using Godot;
using System;
using DataStructures;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class TestProcGen : Node2D
{
	MapGenerator.Map map;
	MapGenerator.Map.RoomPlacementPartialSolution currentSolution;
	public override void _Ready()
	{
		base._Ready();
		map = new MapGenerator.Map();
		example2();
		return;

	}

	public async Task example1()
	{
		var mainHall = map.addRoomType(new MapGenerator.RoomType
		{
			name = "MainHall",
			size = new Vector2I(7, 7),
			debugChar = "M"
		});

		var entranceHall = map.addRoomType(new MapGenerator.RoomType
		{
			name = "EntranceHall",
			size = new Vector2I(3, 3),
			debugChar = "E"
		});

		var securityCheck = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Security",
			size = new Vector2I(4, 3),
			debugChar = "S"
		}
		.setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		.setConstraintForSide(Vector2I.Down, MapGenerator.DoorSideConstraint.Constraint.CantPlace));


		var vault = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Vault",
			size = new Vector2I(5, 5),
			debugChar = "V"
		});

		var guardRoom = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Guard",
			size = new Vector2I(6, 6),
			debugChar = "G"
		});

		var corridor = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Corridor",
			debugChar = "C",
			isVariableSize = true,
			size = new Vector2I(4, 3),
			minSize = new Vector2I(4, 3),
			maxSize = new Vector2I(6, 3),
		}
		);
		// .setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		// .setConstraintForSide(Vector2I.Down, MapGenerator.DoorSideConstraint.Constraint.CantPlace));


		var seed = -441514561;
		seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");

		var connectionGraph = new Graph<int>();
		connectionGraph.addConnection(4, 1);
		connectionGraph.addConnection(3, 1);
		connectionGraph.addConnection(3, 2);
		connectionGraph.addConnection(2, 0);

		connectionGraph.addConnection(0, 6);
		connectionGraph.addConnection(7, 6);
		connectionGraph.addConnection(7, 5);
		connectionGraph.addConnection(3, 5);
		
		var sol = await map.solveConstraintProblem(random, new MapGenerator.Map.RoomPlacementProblem
		{
			roomInstances = new List<MapGenerator.Map.RoomInstance>
			{
				new MapGenerator.Map.RoomInstance {id = 0, roomTypeId = vault},
				new MapGenerator.Map.RoomInstance {id = 1, roomTypeId = securityCheck},
				new MapGenerator.Map.RoomInstance {id = 2, roomTypeId = securityCheck},
				new MapGenerator.Map.RoomInstance {id = 3, roomTypeId = mainHall},
				new MapGenerator.Map.RoomInstance {id = 4, roomTypeId = entranceHall},

				new MapGenerator.Map.RoomInstance {id = 5, roomTypeId = corridor},
				new MapGenerator.Map.RoomInstance {id = 6, roomTypeId = corridor},
				new MapGenerator.Map.RoomInstance {id = 7, roomTypeId = guardRoom},
			},
			roomInstancesConnections = connectionGraph
		});

		map.addSolution(sol);

		GD.Print(map.getRepr(false, true));

	}

	public async Task example2()
	{
		var entrance = map.addRoomType(new MapGenerator.RoomType
		{
			name = "entrance",
			size = new Vector2I(3, 3),
			debugChar = "E"
		});

		var keyA = map.addRoomType(new MapGenerator.RoomType
		{
			name = "KeyA",
			size = new Vector2I(10, 4),
			debugChar = "A"
		});

		var keyB = map.addRoomType(new MapGenerator.RoomType
		{
			name = "KeyB",
			size = new Vector2I(10, 4),
			debugChar = "B"
		});

		var lockA = map.addRoomType(new MapGenerator.RoomType
		{
			name = "LockA",
			size = new Vector2I(4, 4),
			debugChar = "@"
		});

		var lockB = map.addRoomType(new MapGenerator.RoomType
		{
			name = "LockB",
			size = new Vector2I(4, 4),
			debugChar = "§"
		});

		var exit = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Exit",
			size = new Vector2I(3, 3),
			debugChar = "x"
		});

		var corridor = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Corridor",
			debugChar = "C",
			isVariableSize = true,
			size = new Vector2I(4, 3),
			minSize = new Vector2I(4, 3),
			maxSize = new Vector2I(6, 3),
		}
		);
		// .setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		// .setConstraintForSide(Vector2I.Down, MapGenerator.DoorSideConstraint.Constraint.CantPlace));

		
		var hub = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Hub",
			debugChar = "h",
			isVariableSize = true,
			size = new Vector2I(4, 3),
			minSize = new Vector2I(6, 6),
			maxSize = new Vector2I(10, 10),
		}
		);

		var seed = -441514561;
		seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");

		var connectionGraph = new Graph<int>();

		connectionGraph.addConnection(6, 1);
		connectionGraph.addConnection(6, 2);
		connectionGraph.addConnection(6, 0);
		connectionGraph.addConnection(6, 7);
		connectionGraph.addConnection(7, 3);
		

		connectionGraph.addConnection(3, 4);
		connectionGraph.addConnection(4, 5);
		
		var sol = await map.solveConstraintProblem(random, new MapGenerator.Map.RoomPlacementProblem
		{
			roomInstances = new List<MapGenerator.Map.RoomInstance>
			{
				new MapGenerator.Map.RoomInstance {id = 0, roomTypeId = entrance},
				new MapGenerator.Map.RoomInstance {id = 1, roomTypeId = keyA},
				new MapGenerator.Map.RoomInstance {id = 2, roomTypeId = keyB},
				new MapGenerator.Map.RoomInstance {id = 3, roomTypeId = lockA},
				new MapGenerator.Map.RoomInstance {id = 4, roomTypeId = lockB},

				new MapGenerator.Map.RoomInstance {id = 5, roomTypeId = exit},
				new MapGenerator.Map.RoomInstance {id = 6, roomTypeId = hub},
				new MapGenerator.Map.RoomInstance {id = 7, roomTypeId = corridor},
			},
			roomInstancesConnections = connectionGraph
		});

		map.addSolution(sol);

		GD.Print(map.getRepr(false, true));

	}

	private Vector2 tileSize = Vector2.One * 16;
	private Font font = new SystemFont();
	public override void _Draw()
	{
		if (map.currentSol == null)
		{
			return;
		}
		DrawString(font, new Vector2(-1, -1) * 100, map.currentStep.ToString(), HorizontalAlignment.Left, -1, 64);
		foreach (var room in map.currentSol.rooms)
		{
			var rect = room.getRect();
			var tl = rect.Position;
			var size = rect.Size * tileSize;
			var tl1 = MathUtils.Funtions.GetCenteredPositionFromGridIdx(tl, tileSize) -  Vector2.One * tileSize /2;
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
