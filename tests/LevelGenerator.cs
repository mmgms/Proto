using DataStructures;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class LevelGenerator
{
	public MapGenerator.Map map;
	private Vector2I? playerTile;
	private Vector2I? npcTile;
	public void generate()
	{
		map = new MapGenerator.Map();
		//generateFromRoomTypesTest();
		generateAsConstraintSatisf();
		GD.Print(map.getRepr(false, true));
		return;

		var roomA = map.addCircularRoom(new Vector2I(5, 0), 10);
		var roomB = map.addRoomRect(new Vector2I(15, 15), new Vector2I(10, 10));
		var roomC = map.addRoomRect(new Vector2I(30, 0), new Vector2I(10, 10));

		// map.connectRoomsWithCorridor(roomA, roomB);
		// map.connectRoomsWithCorridor(roomA, roomC);
		map.connectRoomsWithCorridor(roomC, roomB);

		var padding = new Vector2I(4, 4);
		var enclosiong = map.addRoomRect(map.getTl() - padding, map.getSize() + padding * 2, true);
		//map.addDoor(roomA, roomB);
		map.addDoor(roomA, enclosiong);

		map.rooms[roomA].isHostile = true;
		map.rooms[roomA].disguisesAllowed = [CharacterScene.DisguiseType.Guard];

		playerTile = map.getPositionInRoom(enclosiong);
		npcTile = map.getPositionInRoom(roomA);

		GD.Print(map.getRepr());
		
	}

	public void generateFromRoomTypesTest()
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
			size = new Vector2I(3, 4),
			debugChar = "S"
		});


		var vault = map.addRoomType(new MapGenerator.RoomType
		{
			name = "Vault",
			size = new Vector2I(5, 5),
			debugChar = "V"
		});

		var connections = new Graph<int>();
		connections.addConnection(entranceHall, securityCheck, true);
		connections.addConnection(mainHall, securityCheck, true);
		connections.addConnection(vault, securityCheck, true);

		var seed = -533373796;
		//seed = System.Environment.TickCount;
		var random = new Random(seed);
		GD.Print($"Seed: {seed}");


		map.generateFromRoomTypes(Vector2I.Zero, random, entranceHall,
		new Dictionary<int, int>
		{
			{vault, 1},
			{securityCheck, 1},
			{entranceHall, 1},
			{mainHall, 1},
		},
		connections
		);
	}

	public async Task generateAsConstraintSatisf()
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


		var seed = -460745186;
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

		if (sol == null)
		{
			GD.Print("No solution found");
			return;
		}
		map.addSolution(sol);
	}

	public void spawn(GridMap gridMap, Action<Transform3D> spawnPlayerAction, Action<Transform3D, AiController.IdleMode> spawnNpcAction, Action<Transform3D> spawnDoorAction)
	{
		spawnGridMapAndDoors(gridMap, spawnDoorAction);
		spawnCharacters(spawnPlayerAction, spawnNpcAction);
	}

	private void spawnCharacters(Action<Transform3D> spawnPlayerAction, Action<Transform3D, AiController.IdleMode> spawnNpcAction)
	{
		if (playerTile != null)
		{
			var cell = new Vector3I(playerTile.Value.X, 0, playerTile.Value.Y);
			var pos = MathUtils.Funtions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
			spawnPlayerAction(new Transform3D(Basis.Identity, pos));
		}

		if (npcTile != null)
		{
			var cell = new Vector3I(npcTile.Value.X, 0, npcTile.Value.Y);
			var pos = MathUtils.Funtions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
			spawnNpcAction(new Transform3D(Basis.Identity, pos), AiController.IdleMode.FollowWall);
			spawnNpcAction(new Transform3D(Basis.Identity, pos), AiController.IdleMode.PatrolPosition);
		}
	}


	private void spawnGridMapAndDoors(GridMap gridMap, Action<Transform3D> spawnDoorAction)
	{
		var groundItem = 1;
		var wallItem = 0;
		foreach (var pos in map.iterateMap())
		{
			var tile = map.getTile(pos);
			var cell = new Vector3I(pos.X, 0, pos.Y);
			switch (tile.type)
			{
				case MapGenerator.Tile.Type.Door:
					var transform3D = new Transform3D(Basis.Identity, Vector3.Zero);
					transform3D.Origin = MathUtils.Funtions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
					spawnDoorAction(transform3D);

					gridMap.SetCellItem(cell, groundItem);
					break;
				case MapGenerator.Tile.Type.Ground:
					gridMap.SetCellItem(cell, groundItem);
					break;
				case MapGenerator.Tile.Type.Wall:
					gridMap.SetCellItem(cell, wallItem);
					break;
			}
		}
	}
}
