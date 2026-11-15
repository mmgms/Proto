using DataStructures;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class LevelGenerator
{
	public MapGenerator.Map map;
	private MapDefinitionsTests.CharactersSpawnPositions spawns;
	public async Task generate()
	{
		map = new MapGenerator.Map();
		spawns = await MapDefinitionsTests.test(map);		
		GD.Print(map.getRepr(false, true));	
	}

	public void spawn(GridMap gridMap, Action<Transform3D> spawnPlayerAction, Action<Transform3D, AiController.IdleMode> spawnNpcAction, Action<Transform3D> spawnDoorAction)
	{
		spawnGridMapAndDoors(gridMap, spawnDoorAction);
		spawnCharacters(spawnPlayerAction, spawnNpcAction);
	}

	private void spawnCharacters(Action<Transform3D> spawnPlayerAction, Action<Transform3D, AiController.IdleMode> spawnNpcAction)
	{
		Vector3 pos = getVec3FromMapTileCoord(spawns.playerSpawn);
		spawnPlayerAction(new Transform3D(Basis.Identity, pos));

		foreach (var npcSpawn in spawns.npcSpawns)
		{
			Vector3 posNpc = getVec3FromMapTileCoord(npcSpawn);
			spawnNpcAction(new Transform3D(Basis.Identity, posNpc), AiController.IdleMode.FollowWall);

		}

	}

	private static Vector3 getVec3FromMapTileCoord(Vector2I npcSpawn)
	{
		var cell = new Vector3I(npcSpawn.X, 0, npcSpawn.Y);
		var pos = MathUtils.Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
		return pos;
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
					var rotId = map.getDoorRotationId(pos);
					var transform3D = new Transform3D(Basis.Identity, Vector3.Zero);
					transform3D.Origin = MathUtils.Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
					transform3D = transform3D.RotatedLocal(Vector3.Up, Mathf.Pi/2);
					transform3D = transform3D.RotatedLocal(Vector3.Up, MathUtils.Definitions.Rotations[rotId]);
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
