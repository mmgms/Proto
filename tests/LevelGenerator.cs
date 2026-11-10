using Godot;
using System;
using System.Linq;

public class LevelGenerator
{
	public MapGenerator.Map map;
	private Vector2I? playerTile;
	private Vector2I? npcTile;
	public void generate()
	{
		
		map = new MapGenerator.Map();

		var roomA = map.addRoomRect(new Vector2I(0, 0), new Vector2I(10, 6));
		var roomB = map.addRoomRect(new Vector2I(0, 3), new Vector2I(12, 4), false, -1, roomA, Vector2I.Right);
		var currRoomid = roomA;
		foreach (var i in Enumerable.Range(0, 4))
		{
			var newRoomId = map.addRoomRect(new Vector2I(0, 0), new Vector2I(4, 4), false, -1, currRoomid, Vector2I.Right);
			map.addDoor(newRoomId, roomB);
			map.addDoor(newRoomId, roomA);
			currRoomid = newRoomId;
			GD.Print(newRoomId);
		}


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
