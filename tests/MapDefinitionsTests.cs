using Godot;
using System;
using System.Threading.Tasks;
using MapGenerator;
using System.Collections.Generic;
using MathUtils;
using System.Linq;

public static class MapDefinitionsTests
{	

	public static async Task<SpawnInfo> test(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
	{
		// var spawns = await vaultExample(map, getRoomObjectById);
		var spawns = await storeExample(random, map, getRoomObjectById);
		// await keyLockExample(map);
		// await houseExample(map);
		// await constraintTest(map);

		GD.Print(map.getRepr(false, true));
		return spawns;

	}

	public static async Task<SpawnInfo> vaultExample(Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
	{
		var mainHall = map.addRoomType(new RoomType
		{
			name = "MainHall",
			size = new Vector2I(8, 8),
			debugChar = "M"
		});

		var entranceHall = map.addRoomType(new RoomType
		{
			name = "EntranceHall",
			size = new Vector2I(4, 4),
			debugChar = "E"
		}
		.setConstraintForSide(Vector2I.Down, DoorSideConstraint.Type.ReservedForEntrance)
		);

		var securityCheck = map.addRoomType(new RoomType
		{
			name = "Security",
			size = new Vector2I(6, 4),
			debugChar = "S"
		}
		.setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Type.CantPlace)
		.setConstraintForSide(Vector2I.Down, MapGenerator.DoorSideConstraint.Type.CantPlace));


		var vault = map.addRoomType(new RoomType
		{
			name = "Vault",
			size = new Vector2I(6, 6),
			debugChar = "V",
			isHostile = true,
			allowedDisguises = [CharacterScene.DisguiseType.Guard],
			roomThemeName = "vault"
		});

		var guardRoom = map.addRoomType(new RoomType
		{
			name = "Guard",
			size = new Vector2I(7, 7),
			debugChar = "G",
			roomThemeName = "guardRoom"
		});

		var corridor = map.addRoomType(new RoomType
		{
			name = "Corridor",
			debugChar = "C",
			isVariableSize = true,
			size = new Vector2I(5, 4),
			minSize = new Vector2I(5, 4),
			maxSize = new Vector2I(7, 4),
		}
		);
		// .setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		// .setConstraintForSide(Vector2I.Down, MapGenerator.DoorSideConstraint.Constraint.CantPlace));


		var seed = -284409592;
		//seed = System.Environment.TickCount;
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
		problem.connect(entranceHall, 1, guardRoom, 0);

		var sol = await map.solveConstraintProblem(random, problem);

		var bank = map.addCompoundRoomType(sol);
		map.roomTypes[bank].isTrespassing = true;

		var outside = map.addRoomType(new RoomType
		{
			name = "Outside",
			debugChar = "O",
			size = new Vector2I(10, 20),
			roomThemeName = "outside"
		});

		var problem1 = new RoomPlacementProblem();
		problem1.connect(bank, 0, outside, 0);

		var sol1 = await map.solveConstraintProblem(random, problem1);

		map.addSolution(sol1);

		var npcRoomId = map.iterateAllRoomsOfType(outside).First();
		var (doorPos, otherRoomId) = map.getConnectedDoorsForRoom(npcRoomId).First();
		var pos = map.getPositionInFrontOfDoor(doorPos, npcRoomId).Value;
		var guardsSpawns = Functions.getNeighbours4(pos).Where((x) => 
			map.getTile(x).type == MapGenerator.Tile.Type.Ground
			&& Functions.getNeighbours4(x).Any((n) => map.getTile(n).type == MapGenerator.Tile.Type.Wall)	
		).Take(2).ToList();

		var spawns = new SpawnInfo
		{
			playerSpawn = getRandomPositionInRoomType(random, map, outside),
			npcSpawns = [
				new NpcSpawn {transform = new Transform2D(0, guardsSpawns[0]), idleMode = AiController.IdleMode.PatrolDoor}, 
				new NpcSpawn {transform = new Transform2D(0, guardsSpawns[1]), idleMode = AiController.IdleMode.FollowWall, keyId = Definitions.KeyId.SecurityRoom},
			],
			lockedDoors = {{doorPos, Definitions.KeyId.SecurityRoom}}
		};
		foreach (var i in Enumerable.Range(0, 3))
		{
			spawns.itemSpawns.Add((ItemId.Brick, getRandomPositionInRoomType(random, map, outside)));
		}

		var allSecRoom = map.iterateAllRoomsOfType(securityCheck).ToList();

		if (getRoomObjectById != null)
		{
			foreach (var roomId in allSecRoom)
			{
				var id = map.addObject((int)RoomObjectId.MetalDetector, getRoomObjectById(RoomObjectId.MetalDetector).size, new Vector2I(2, 1), 1, roomId);

				var globPlacement = map.getRoomGlobalPlacement(id); 
				var objTranform = new Transform2D(
					MathUtils.Definitions.Rotations[globPlacement.rotationId], 
					globPlacement.centerOfRotation);
				spawns.objectSpawns.Add((RoomObjectId.MetalDetector, objTranform));
				
			}
			
		}

		foreach (var roomId in map.iterateAllRoomsOfType(securityCheck))
		{
			spawns.itemSpawns.Add((ItemId.Granade, getRandomPositionInRoom(random, map, roomId)));

			var p = map.iterateUnoccupiedPositionInRoom(roomId).First();
			spawns.npcSpawns.Add(new NpcSpawn {transform = new Transform2D(0, p), idleMode = AiController.IdleMode.PatrolPosition});
		}
		return spawns;
	}


	public static async Task<SpawnInfo> storeExample(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
	{
		var storeFront = map.addRoomType(new RoomType
		{
			name = "StoreFront",
			size = new Vector2I(9, 8),
			debugChar = "F"
		}.setConstraintForSide(Vector2I.Up, DoorSideConstraint.Type.ReservedForEntrance));

		var backRoom = map.addRoomType(new RoomType
		{
			name = "BackRoom",
			size = new Vector2I(4, 4),
			debugChar = "B"
		}.setConstraintForSide(Vector2I.Left, DoorSideConstraint.Type.ReservedForEntrance));

		var shop = map.addRoomType(new RoomType
		{
			name = "shop",
			size = new Vector2I(5, 6),
			debugChar = "S"
		}
		.setConstraintForSide(Vector2I.Left, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSide(Vector2I.Right, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSide(Vector2I.Down, DoorSideConstraint.Type.CantPlace)
		
		);

		var problem = new RoomPlacementProblem();
		problem.connect(storeFront, 0, backRoom, 0);

		var sol = await map.solveConstraintProblem(random, problem);

		var store = map.addCompoundRoomType(sol);
		map.roomTypes[store].name = "store";
		map.roomTypes[store].roomThemeName = "vault";
		map.roomTypes[store].isTrespassing = true;
		map.roomTypes[store].allowedDisguises = [CharacterScene.DisguiseType.Guard];

		var outside = map.addCompoundRoomType([
			new RoomPlacement
			{
				instanceId = 0,
				centerOfRotation = Vector2I.Zero,
				roomType = map.roomTypes[store],
				finalSize = map.roomTypes[store].size
			},
			new RoomPlacement
			{
				instanceId = 1,
				centerOfRotation = new Vector2I(20, 5),
				rotationId = 3,
				roomType = map.roomTypes[shop],
				finalSize = map.roomTypes[shop].size
			}
		], 4);
		map.roomTypes[outside].name = "outside";
		map.roomTypes[outside].roomThemeName = "outside";
		map.roomTypes[outside].debugChar = "O";
		map.roomTypes[outside].isOutside = true;

		map.addRoomPlacement(new RoomPlacement
		{
			roomType = map.roomTypes[outside],
			finalSize = map.roomTypes[outside].size
		});

		map.buildDoorList();
		var pos = map.findDoorPositionsByRoomTypes(outside, backRoom).First();
		var posFrontRoom = map.findDoorPositionsByRoomTypes(outside, storeFront).First();
		var outsideId = map.findRoomPlacementByRoomTypeId(outside).Value;
		var shopId = map.findRoomPlacementByRoomTypeId(shop).Value;

		var posGuard = map.getPositionInFrontOfDoorIntoRoomType(posFrontRoom, outside).Value;
		var guardsSpawns = getGuardSpawnFromInFrontOfDoorPos(map, posGuard);

		var (shopOwnerRot, shopOwnerSpawn) = map.getGlobalTransformFromLocalInRoomId(2, new Vector2I(1, 4), shopId);

		var spawns = new SpawnInfo
		{
			lockedDoors = {{pos, Definitions.KeyId.SecurityRoom}},
			npcSpawns = [
				// new NpcSpawn {transform = new Transform2D(0, guardsSpawns[0]), idleMode = AiController.IdleMode.PatrolDoor},
				// new NpcSpawn {transform = new Transform2D(0, guardsSpawns[1]), idleMode = AiController.IdleMode.PatrolDoor},
				new NpcSpawn {
					transform = new Transform2D(MathUtils.Definitions.Rotations[shopOwnerRot], shopOwnerSpawn), 
					idleMode = AiController.IdleMode.PatrolPosition,
					npcType = Definitions.NpcType.ShopKeeper},
				// new NpcSpawn {
				// 	transform = new  Transform2D(0, map.iterateUnoccupiedPositionInRoom(outsideId).First()), 
				// 	idleMode = AiController.IdleMode.FollowWall, 
				// 	keyId = Definitions.KeyId.SecurityRoom}
			],
			objectSpawns = [
				(RoomObjectId.Loot, new Transform2D(0, getRandomPositionInRoomType(random, map, backRoom))
				),
			
			]

		};

		var allShopRooms = map.iterateAllRoomsOfType(shop).ToList();

		if (getRoomObjectById != null)
		{
			foreach (var roomId in allShopRooms)
			{
				var id = map.addObject((int)RoomObjectId.ShopCounter, getRoomObjectById(RoomObjectId.ShopCounter).size, new Vector2I(0, 3), 0, roomId);

				var globPlacement = map.getRoomGlobalPlacement(id); 
				var objTranform = new Transform2D(
					MathUtils.Definitions.Rotations[globPlacement.rotationId], 
					globPlacement.centerOfRotation);
				spawns.objectSpawns.Add((RoomObjectId.ShopCounter, objTranform));
				
			}
			
		}

		spawns.playerSpawn = map.iterateUnoccupiedPositionInRoom(shopId).First();
		spawns.itemSpawns.Add((ItemId.SoldierBoots, map.iterateUnoccupiedPositionInRoom(shopId).First()));

		return spawns;

	}

	private static List<Vector2I> getGuardSpawnFromInFrontOfDoorPos(Map map, Vector2I pos)
	{
		return Functions.getNeighbours4(pos).Where((x) => 
			map.getTile(x).type == MapGenerator.Tile.Type.Ground
			&& Functions.getNeighbours4(x).Any((n) => map.getTile(n).type == MapGenerator.Tile.Type.Wall)	
		).Take(2).ToList();

	}
	private static Vector2I getRandomPositionInRoomType(Random random, Map map, int roomTypeId)
	{
		var id = map.findRoomPlacementByRoomTypeId(roomTypeId).Value;
		return Functions.sampleInRect(random, map.getRoomGlobalPlacement(id).getInsideRect());
	}
	private static Vector2I getRandomPositionInRoom(Random random, Map map, int id)
	{
		return Functions.sampleInRect(random, map.getRoomGlobalPlacement(id).getInsideRect());
	}

	public static async Task keyLockExample(Map map)
	{
		var entrance = map.addRoomType(new RoomType
		{
			name = "entrance",
			size = new Vector2I(3, 3),
			debugChar = "E"
		}
		.setConstraintForSide(Vector2I.Down, DoorSideConstraint.Type.ReservedForEntrance)
		);

		var keyA = map.addRoomType(new RoomType
		{
			name = "KeyA",
			size = new Vector2I(10, 4),
			debugChar = "A"
		});

		var keyB = map.addRoomType(new RoomType
		{
			name = "KeyB",
			size = new Vector2I(10, 4),
			debugChar = "B"
		});

		var lockA = map.addRoomType(new RoomType
		{
			name = "LockA",
			size = new Vector2I(4, 4),
			debugChar = "@"
		});

		var lockB = map.addRoomType(new RoomType
		{
			name = "LockB",
			size = new Vector2I(4, 4),
			debugChar = "§"
		});

		var exit = map.addRoomType(new RoomType
		{
			name = "Exit",
			size = new Vector2I(3, 3),
			debugChar = "x"
		});

		var corridor = map.addRoomType(new RoomType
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

		
		var hub = map.addRoomType(new RoomType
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
	}

	public static async Task houseExample(Map map)
	{
		var livingRoom = map.addRoomType(new RoomType
		{
			name = "liv",
			size = new Vector2I(6, 5),
			debugChar = "L"
		}
		.setConstraintForSide(Vector2I.Up, MapGenerator.DoorSideConstraint.Type.CantPlace)
		//.setConstraintForSide(Vector2I.Left, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		//.setConstraintForSide(Vector2I.Right, MapGenerator.DoorSideConstraint.Constraint.CantPlace)
		);

		
		var kitchen = map.addRoomType(new RoomType
		{
			name = "k",
			size = new Vector2I(4, 5),
			debugChar = "K"
		});

		var bathroom = map.addRoomType(new RoomType
		{
			name = "b",
			size = new Vector2I(3, 4),
			debugChar = "B"
		});

		var corridor = map.addRoomType(new RoomType
		{
			name = "c",
			size = new Vector2I(4, 9),
			debugChar = "c"
		});

		var bedroom = map.addRoomType(new RoomType
		{
			name = "b",
			size = new Vector2I(7, 5),
			debugChar = "b"
		});

		var stairs = map.addRoomType(new RoomType
		{
			name = "s",
			size = new Vector2I(5, 5),
			debugChar = "s"
		});

		var entrance = map.addRoomType(new RoomType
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

		// return;

		var house = map.addCompoundRoomType(sol);

		var problem2 = new RoomPlacementProblem();
		problem2.connect(house, 0, house, 1);

		var sol2 = await map.solveConstraintProblem(random, problem2);
		map.addSolution(sol2);
	}
	
	public static async Task constraintTest(Map map)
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
	}

}