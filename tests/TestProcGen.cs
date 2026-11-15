using Godot;
using System;
using DataStructures;
using System.Collections.Generic;
using System.Threading.Tasks;
using MapGenerator;

public partial class TestProcGen : Node2D
{
	MapGenerator.Map map;
	RoomPlacementPartialSolution currentSolution;
	public override void _Ready()
	{
		base._Ready();
		map = new MapGenerator.Map();
		example3();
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
		}
		.setConstraintForSide(Vector2I.Down, DoorSideConstraint.Type.ReservedForEntrance)
		);

		var securityCheck = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Security",
			size = new Vector2I(5, 3),
			debugChar = "S"
		}
		.setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Type.CantPlace)
		.setConstraintForSide(Vector2I.Down, MapGenerator.DoorSideConstraint.Type.CantPlace));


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

		var problem = new RoomPlacementProblem();
		problem.connect(entranceHall, 0, securityCheck, 0);
		problem.connect(securityCheck, 0, mainHall, 0);
		problem.connect(securityCheck, 1, mainHall, 0);
		problem.connect(securityCheck, 1, vault, 0);
		problem.connect(corridor, 0, vault, 0);
		problem.connect(corridor, 0, guardRoom, 0);
		problem.connect(corridor, 1, guardRoom, 0);
		problem.connect(corridor, 1, mainHall, 0);

		var sol = await map.solveConstraintProblem(random, problem);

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
		}
		.setConstraintForSide(Vector2I.Down, DoorSideConstraint.Type.ReservedForEntrance)
		);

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

		var seed = -350601530;
		seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");

		var problem = new RoomPlacementProblem();

		problem.connect(entrance, 0, hub, 0);
		problem.connect(keyA, 0, hub, 0);
		problem.connect(keyB, 0, hub, 0);
		problem.connect(hub, 0, corridor, 0);
		problem.connect(lockA, 0, corridor, 0);
		problem.connect(lockA, 0, lockB, 0);
		problem.connect(exit, 0, lockB, 0);
		
		var sol = await map.solveConstraintProblem(random, problem); 

		map.addSolution(sol);

		GD.Print(map.getRepr(false, true));

	}
	public async Task example3()
	{
		var livingRoom = map.addRoomType(new MapGenerator.RoomType
		{
			name = "liv",
			size = new Vector2I(6, 5),
			debugChar = "L"
		}
		.setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Type.CantPlace)
		//.setConstraintForSide(Vector2I.Left, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		//.setConstraintForSide(Vector2I.Right, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		);

		
		var kitchen = map.addRoomType(new MapGenerator.RoomType
		{
			name = "k",
			size = new Vector2I(4, 5),
			debugChar = "K"
		});

		var bathroom = map.addRoomType(new MapGenerator.RoomType
		{
			name = "b",
			size = new Vector2I(3, 4),
			debugChar = "B"
		});

		var corridor = map.addRoomType(new MapGenerator.RoomType
		{
			name = "c",
			size = new Vector2I(4, 9),
			debugChar = "c"
		});

		var bedroom = map.addRoomType(new MapGenerator.RoomType
		{
			name = "b",
			size = new Vector2I(7, 5),
			debugChar = "b"
		});

		var stairs = map.addRoomType(new MapGenerator.RoomType
		{
			name = "s",
			size = new Vector2I(5, 5),
			debugChar = "s"
		});

		var entrance = map.addRoomType(new MapGenerator.RoomType
		{
			name = "e",
			size = new Vector2I(4, 4),
			debugChar = "e"
		}.setConstraintForSide(Vector2I.Down, DoorSideConstraint.Type.ReservedForEntrance));

		var seed = -361990874;
		seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");

		var problem = new RoomPlacementProblem();
		problem.connect(livingRoom, 0, corridor, 0);
		problem.connect(livingRoom, 0, entrance, 0);
		problem.connect(livingRoom, 0, kitchen, 0);
		problem.connect(corridor, 0, stairs, 0);
		problem.connect(corridor, 0, bedroom, 0);
		problem.connect(bathroom, 0, bedroom, 0);

		var sol = await map.solveConstraintProblem(random, problem);

		// map.addSolution(sol);

		// GD.Print(map.getRepr(false, true));
		// return;

		var house = map.addCompoundRoomType(sol);

		var problem2 = new RoomPlacementProblem();
		problem2.connect(house, 0, house, 1);

		var sol2 = await map.solveConstraintProblem(random, problem2);
	

		map.addSolution(sol2);

		GD.Print(map.getRepr(false, true));

	}
	
	public async Task example4()
	{
		var A = map.addRoomType(new RoomType
		{
			name = "A",
			size = new Vector2I(7, 5),
			debugChar = "A"
		}
		.setConstraintForSide(Vector2I.Down, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSide(Vector2I.Left, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSide(Vector2I.Right, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSide(Vector2I.Up, DoorSideConstraint.Type.OnlyOnCenter)
		//.setConstraintForSide(Vector2I.Left, DoorSideConstraint.Constraint.CantPlace)
		//.setConstraintForSide(Vector2I.Right, DoorSideConstraint.Constraint.CantPlace)
		);

		var B = map.addRoomType(new RoomType
		{
			name = "B",
			size = new Vector2I(3, 3),
			debugChar = "B"
		});


		var seed = -354826264;
		//seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");

		var problem = new RoomPlacementProblem();
		problem.connect(A, 0, B, 0);

		var sol = await map.solveConstraintProblem(random, problem);

		map.addSolution(sol);

		GD.Print(map.getRepr(false, true));
		return;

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
