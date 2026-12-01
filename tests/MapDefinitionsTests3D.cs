using Godot;
using System;
using System.Threading.Tasks;
using MapGenerator3D;
using System.Collections.Generic;
using MathUtils;
using System.Linq;




public static class MapDefinitionsTests3D
{
	
	public static async Task<SpawnInfo> test(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
	{
		var spawns = await example(random, map, getRoomObjectById);

		GD.Print(map.getRepr(false, true));
		return spawns;
	}

	public static async Task<SpawnInfo> example(Random random, Map map, Func<RoomObjectId, RoomObject> getRoomObjectById)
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
		.setConstraintForSideHeight(Vector2I.Left, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Right, 0, DoorSideConstraint.Type.CantPlace)
		.setConstraintForSideHeight(Vector2I.Down, 0, DoorSideConstraint.Type.CantPlace));

		var problem = new RoomPlacementProblem();
		problem.connect(oneStory, 0, stairs, 0);
		problem.connect(oneStory, 1, stairs, 0);

		var sol = await map.solveConstraintProblem(random, problem);

		var comp = map.addCompoundRoomType(sol);
		map.roomTypes[comp].name = "comp";


		var outside = map.addCompoundRoomType([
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
}