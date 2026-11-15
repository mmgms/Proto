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
	public async Task generate()
	{
		map = new MapGenerator.Map();
		await MapDefinitionsTests.test(map);		
		GD.Print(map.getRepr(false, true));
		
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
			var pos = MathUtils.Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
			spawnPlayerAction(new Transform3D(Basis.Identity, pos));
		}

		if (npcTile != null)
		{
			var cell = new Vector3I(npcTile.Value.X, 0, npcTile.Value.Y);
			var pos = MathUtils.Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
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
					transform3D.Origin = MathUtils.Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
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
