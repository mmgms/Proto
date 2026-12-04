using Godot;
using System;
using System.Threading.Tasks;
using MapGenerator3D;
using System.Collections.Generic;
using MathUtils;
using System.Linq;




public static class MapDefinitionsTests3D
{
	
	public static async Task<SpawnInfo3D> test(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
	{
		var spawns = await storeExample(random, map, getRoomObjectById);

		GD.Print(map.getRepr(false, true));
		return spawns;
	}

	public static async Task<SpawnInfo3D> vaultExample(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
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
		.setConstraintForSideHeight(Vector2I.Down, 0, DoorSideConstraint.Type.ReservedForEntrance)
		);

		var securityCheck = map.addRoomType(new RoomType
		{
			name = "Security",
			size = new Vector2I(6, 4),
			debugChar = "S"
		}
		.setConstraintForSideHeight(Vector2I.Up, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Down, 0,  DoorSideConstraint.Type.CantPlace));


		var vault = map.addRoomType(new RoomType
		{
			name = "Vault",
			size = new Vector2I(6, 6),
			debugChar = "V",
			isHostile = true,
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
		return null;
	}

	public static async Task<SpawnInfo3D> example2floors(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
	{

		var twoStory = map.addRoomType(new RoomType
		{
			name = "twoStory",
			size = new Vector2I(5, 5),
			height = 2,
			debugChar = "2"
		}
		.setConstraintForSideHeight(Vector2I.Left, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Right, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Down, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintHeight(1, DoorSideConstraint.Type.CantPlace)		
		);

		var stairs = map.addRoomType(new RoomType
		{
			name = "stairs",
			size = new Vector2I(6, 4),
			height = 2,
			debugChar = "S"
		}
		.setConstraintHeight(0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Left, 0, DoorSideConstraint.Type.None)

		.setConstraintHeight(1, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Right, 1, DoorSideConstraint.Type.None)
		);

		var oneStory = map.addRoomType(new RoomType
		{
			name = "oneStory",
			size = new Vector2I(5, 5),
			height = 1,
			debugChar = "1"
		}
		.setConstraintForSideHeight(Vector2I.Left, 0, DoorSideConstraint.Type.ReservedForEntrance)
		.setConstraintForSideHeight(Vector2I.Right, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Down, 0, DoorSideConstraint.Type.CantPlace));

		var problem = new RoomPlacementProblem();
		problem.connect(oneStory, 0, stairs, 0);
		problem.connect(oneStory, 1, stairs, 0);

		var sol = await map.solveConstraintProblem(random, problem);

		var comp = map.addCompoundRoomType(sol);
		map.roomTypes[comp].name = "comp";


		var outside = map.addCompoundRoomTypeTest([
			new RoomPlacement
			{
				instanceId = 0,
				centerOfRotation = Vector2I.Zero,
				roomType = map.roomTypes[twoStory],
				finalSize = map.roomTypes[twoStory].size,
				finalHeight = map.roomTypes[twoStory].height
			},
			new RoomPlacement
			{
				instanceId = 1,
				centerOfRotation = new Vector2I(10, 10),
				rotationId = 3,
				roomType = map.roomTypes[comp],
				finalSize = map.roomTypes[comp].size,
				finalHeight = map.roomTypes[comp].height
			}
		], 4);
		map.roomTypes[outside].name = "outside";
		map.roomTypes[outside].roomThemeName = "outside";
		map.roomTypes[outside].debugChar = "_";
		map.roomTypes[outside].isOutside = true;

		map.addRoomPlacement(new RoomPlacement
		{
			roomType = map.roomTypes[outside],
			finalSize = map.roomTypes[outside].size,
			finalHeight = map.roomTypes[outside].height,
		});

		map.buildDoorList();

		return null;
	}

	public static async Task<SpawnInfo3D> storeExample(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
	{
		var storeFront = map.addRoomType(new RoomType
		{
			name = "StoreFront",
			size = new Vector2I(9, 8),
			debugChar = "F"
		}.setConstraintForSideHeight(Vector2I.Up, 0, DoorSideConstraint.Type.ReservedForEntrance));

		var backRoom = map.addRoomType(new RoomType
		{
			name = "BackRoom",
			size = new Vector2I(4, 4),
			debugChar = "B"
		}.setConstraintForSideHeight(Vector2I.Left, 0, DoorSideConstraint.Type.ReservedForEntrance));

		var topRoom = map.addRoomType(new RoomType
		{
			name = "topRoom",
			size = new Vector2I(4, 4),
			debugChar = "T",
			hasWindows = true
		});

		var stairs = map.addRoomType(new RoomType
		{
			name = "stairs",
			size = new Vector2I(8, 4),
			height = 2,
			debugChar = "S"
		}
		.setConstraintHeight(0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Left, 0, DoorSideConstraint.Type.None)

		.setConstraintHeight(1, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Right, 1, DoorSideConstraint.Type.None)
		);

		var shop = map.addRoomType(new RoomType
		{
			name = "shop",
			size = new Vector2I(5, 6),
			debugChar = "S",
			height = 2,
			hasWindows = true
		}
		.setConstraintForSideHeight(Vector2I.Left, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Right, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Down, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintHeight(1, DoorSideConstraint.Type.CantPlace)
		
		);

		var problem = new RoomPlacementProblem();
		problem.connect(storeFront, 0, backRoom, 0);
		problem.connect(storeFront, 0, stairs, 0);
		problem.connect(stairs, 0, topRoom, 0);
		problem.connect(stairs, 1, topRoom, 0);
		problem.connect(stairs, 1, topRoom, 1);

		problem.forceAbove(topRoom, 0, storeFront, 0);
		problem.forceAbove(topRoom, 1, topRoom, 0);

		var sol = await map.solveConstraintProblem(random, problem);

		var store = map.addCompoundRoomType(sol);
		map.roomTypes[store].name = "store";
		map.roomTypes[store].roomThemeName = "no_walls";
		map.roomTypes[store].isTrespassing = true;
		map.roomTypes[store].allowedDisguises = [CharacterScene.DisguiseType.Guard];

		var outside = map.addCompoundRoomTypeTest([
			new RoomPlacement
			{
				instanceId = 0,
				centerOfRotation = Vector2I.Zero,
				roomType = map.roomTypes[store],
				finalSize = map.roomTypes[store].size,
				finalHeight = map.roomTypes[store].height
			},
			// new RoomPlacement
			// {
			// 	instanceId = 1,
			// 	centerOfRotation = new Vector2I(20, 5),
			// 	rotationId = 3,
			// 	roomType = map.roomTypes[shop],
			// 	finalSize = map.roomTypes[shop].size,
			// 	finalHeight = map.roomTypes[shop].height
			// }
		], 4);
		map.roomTypes[outside].name = "outside";
		map.roomTypes[outside].roomThemeName = "outside";
		map.roomTypes[outside].debugChar = "O";
		map.roomTypes[outside].isOutside = true;

		map.addRoomPlacement(new RoomPlacement
		{
			roomType = map.roomTypes[outside],
			finalSize = map.roomTypes[outside].size,
			finalHeight = 1
		});

		map.buildDoorList();
		map.addWindows(random, 1f);

		var pos = map.findDoorPositionsByRoomTypes(outside, backRoom).First();
		var posFrontRoom = map.findDoorPositionsByRoomTypes(outside, storeFront).First();
		var outsideId = map.findRoomPlacementByRoomTypeId(outside).Value;
		var shopId = map.findRoomPlacementByRoomTypeId(shop).Value;
		var frId = map.findRoomPlacementByRoomTypeId(storeFront).Value;

		var posGuard = map.getPositionInFrontOfDoorIntoRoomType(posFrontRoom, outside).Value;
		var guardsSpawns = getGuardSpawnFromInFrontOfDoorPos(map, posGuard);

		var (shopOwnerRot, shopOwnerSpawn) = map.getGlobalTransformFromLocalInRoomId(2, new Vector3I(1, 4, 0), shopId);

		var spawns = new SpawnInfo3D
		{
			lockedDoors = {{pos, Definitions.KeyId.SecurityRoom}},
			npcSpawns = [
				new NpcSpawn3D {transform = new Transform3D(Basis.Identity, guardsSpawns[0]), idleMode = AiController.IdleMode.PatrolDoor},
				new NpcSpawn3D {transform = new Transform3D(Basis.Identity, guardsSpawns[1]), idleMode = AiController.IdleMode.PatrolDoor},
				new NpcSpawn3D {
					transform = new Transform3D(Basis.Identity.Rotated(Vector3.Up, MathUtils.Definitions.Rotations[shopOwnerRot]), shopOwnerSpawn),
					idleMode = AiController.IdleMode.PatrolPosition,
					npcType = Definitions.NpcType.ShopKeeper},
				new NpcSpawn3D {
					transform = new  Transform3D(Basis.Identity, map.iterateUnoccupiedPositionInRoom(outsideId).First()), 
					idleMode = AiController.IdleMode.FollowWall, 
					keyId = Definitions.KeyId.SecurityRoom}
			],
			objectSpawns = [
				(RoomObjectId.Loot, new Transform3D(Basis.Identity, getRandomPositionInRoomType(random, map, backRoom)), Vector3I.Zero),
			
			]

		};

		var allShopRooms = map.iterateAllRoomsOfType(shop).ToList();

		if (getRoomObjectById != null)
		{
			foreach (var roomId in allShopRooms)
			{
				var id = map.addObject((int)RoomObjectId.ShopCounter, getRoomObjectById(RoomObjectId.ShopCounter).size, 1, new Vector2I(0, 3), 0, roomId);

				var globPlacement = map.getRoomGlobalPlacement(id); 
				var objTranform = new Transform3D(
					Basis.Identity.Rotated(Vector3.Up, MathUtils.Definitions.Rotations[globPlacement.rotationId]), 
					new Vector3(globPlacement.centerOfRotation.X, globPlacement.centerOfRotation.Y, globPlacement.zStart));
				spawns.objectSpawns.Add((RoomObjectId.ShopCounter, objTranform, Vector3I.Zero));
			}
			
		}

		var allStairsRom = map.iterateAllRoomsOfType(stairs).ToList();

		var stairsSize = new Vector3I(3, 2, 3);
		var platformSize = new Vector3I(2, 4, 3);
		var stairsId = 0;

		foreach (var roomId in allStairsRom)
		{
			stairsId = roomId;
			var id = map.addObject((int)RoomObjectId.Stairs, new Vector2I(stairsSize.X, stairsSize.Y), stairsSize.Z, new Vector2I(3, 0), 0, roomId);
			var idObs = map.addObject((int)RoomObjectId.Obstacle, new Vector2I(platformSize.X, platformSize.Y), stairsSize.Z, new Vector2I(6, 0), 0, roomId);

			var globPlacement = map.getRoomGlobalPlacement(id); 
			var objTranform = new Transform3D(
				Basis.Identity.Rotated(Vector3.Up, MathUtils.Definitions.Rotations[globPlacement.rotationId]), 
				new Vector3(globPlacement.centerOfRotation.X, globPlacement.centerOfRotation.Y, globPlacement.zStart));
			spawns.objectSpawns.Add((RoomObjectId.Stairs, objTranform, stairsSize));

			var globPlacementObs = map.getRoomGlobalPlacement(idObs); 
			var objTranformObs = new Transform3D(
				Basis.Identity.Rotated(Vector3.Up, MathUtils.Definitions.Rotations[globPlacementObs.rotationId]), 
				new Vector3(globPlacementObs.centerOfRotation.X, globPlacementObs.centerOfRotation.Y, globPlacementObs.zStart));
			spawns.objectSpawns.Add((RoomObjectId.Obstacle, objTranformObs, platformSize));
		}

		spawns.playerSpawn = map.iterateUnoccupiedPositionInRoom(frId).First();
		spawns.itemSpawns.Add((ItemId.SoldierBoots, map.iterateUnoccupiedPositionInRoom(shopId).First()));

		return spawns;

	}



	private static List<Vector3I> getGuardSpawnFromInFrontOfDoorPos(Map map, Vector3I pos)
	{
		return Functions.getNeighbours4XY(pos).Where((x) => 
			map.getTile(x).type == MapGenerator3D.Tile.Type.Ground
			&& Functions.getNeighbours4XY(x).Any((n) => map.getTile(n).type == MapGenerator3D.Tile.Type.Wall)	
		).Take(2).ToList();

	}

	private static Vector3I getRandomPositionInRoomType(Random random, Map map, int roomTypeId)
	{
		var id = map.findRoomPlacementByRoomTypeId(roomTypeId).Value;
		var placement = map.getRoomGlobalPlacement(id);
		var xy = Functions.sampleInRect(random, placement.getInsideRect()); 
		return new Vector3I(xy.X, xy.Y, placement.zStart);
	}
}