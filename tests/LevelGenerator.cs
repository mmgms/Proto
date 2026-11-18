using DataStructures;
using Godot;
using MapGenerator;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class LevelGenerator
{
	public MapGenerator.Map map;
	private MapDefinitionsTests.CharactersSpawnPositions spawns;

	private int groundItemBlueprintId = 1;
	private int wallItemBluePrintId = 0;

	private String floorItemNamPrefix = "floor_";
	private String wallItemNamPrefix = "wall_";

	public void updateMeshLibrary(List<RoomTheme> themes, Mesh floorMesh, MeshLibrary meshLibrary)
	{
		
		foreach (var theme in themes)
		{
			var resName = GenericUtils.Files.getFileNameOfResource(theme);
			var floorName = $"{floorItemNamPrefix}{resName}";
			var wallName = $"{wallItemNamPrefix}{resName}";
			if (theme.floorMaterial != null)
			{
				createMeshLibraryItemFromBP(floorName, theme.floorMaterial, groundItemBlueprintId, meshLibrary);
			}
			// if (theme.wallMaterial != null)
			// {
			// 	createMeshLibraryItemFromBP(wallName, theme.wallMaterial, wallItemBluePrintId, meshLibrary);
			// }
		}
		ResourceSaver.Save(meshLibrary, meshLibrary.ResourcePath);
	}

	public void createMeshLibraryItemFromBP(String name, Material material, int blueprintId, MeshLibrary meshLibrary)
	{
		var existingItemName = meshLibrary.FindItemByName(name); 
		if (existingItemName != -1)
		{
			meshLibrary.RemoveItem(existingItemName);
		}

		var id = meshLibrary.GetLastUnusedItemId();
		meshLibrary.CreateItem(id);

		meshLibrary.SetItemName(id, name);

		var clonedMesh = meshLibrary.GetItemMesh(blueprintId).Duplicate() as Mesh;
		clonedMesh.SurfaceSetMaterial(0, material);
		meshLibrary.SetItemMesh(id, clonedMesh);
		meshLibrary.SetItemMeshTransform(id, meshLibrary.GetItemMeshTransform(blueprintId));
		meshLibrary.SetItemShapes(id, meshLibrary.GetItemShapes(blueprintId));
	}

	public async Task generate()
	{
		map = new MapGenerator.Map();
		spawns = await MapDefinitionsTests.test(map);

		var tiles = iterateMapAndGenerateTiles(map);

		GD.Print(map.getRepr(false, true));	
		GD.Print(map.getReprCustom((pos) =>
		{
			if (!tiles.ContainsKey(pos))
			{
				return " ";
			}
			var tile = tiles[pos];
			if (tile.type == GridMapTile.Type.Ground)
			{
				return " ";
			}
			if (tile.type == GridMapTile.Type.Door)
			{
				if (tile.rotationId == 0)
				{
					return "-";
				} 
				if (tile.rotationId == 1)
				{
					return "|";
				} 
				if (tile.rotationId == 2)
				{
					return "_";
				} 
				if (tile.rotationId == 3)
				{
					return "|";
				} 
				return " ";
			}
			if (tile.type == GridMapTile.Type.StraightWall)
			{
				if (tile.rotationId == 0)
				{
					return "\u2500";
				} 
				if (tile.rotationId == 1)
				{
					return "\u2502";
				} 
				if (tile.rotationId == 2)
				{
					return "\u2500";
				} 
				if (tile.rotationId == 3)
				{
					return "\u2502";
				} 
				return " ";
			}
			if (tile.type == GridMapTile.Type.Corner)
			{
				if (tile.rotationId == 0)
				{
					return "\u250C";
				} 
				if (tile.rotationId == 1)
				{
					return "\u2510";
				} 
				if (tile.rotationId == 2)
				{
					return "\u2518";
				} 
				if (tile.rotationId == 3)
				{
					return "\u2514";
				} 
				return " ";
			}
			return tile.type.ToString()[0].ToString();
		}, true));	

	}


	public struct GridMapTile
	{
		public enum Type {Ground, Corner, StraightWall, Door}
		public Type type; 
		public int rotationId;
	}

	public Dictionary<Vector2I, GridMapTile> iterateMapAndGenerateTiles(MapGenerator.Map map)
	{
		var tiles = new Dictionary<Vector2I, GridMapTile>();

		foreach (var roomId in map.iterateRoomsLeafToRootBiggerFirst())
		{
			var room = map.rooms[roomId];
			GD.Print(room.roomType.name);
			generateGridMapTilesPerRoom(tiles, room);
		}		


		return tiles;
	}

	//##  : corner default orientation 
	//#_ 

	//##  : straight wall default orientation 
	//__ 

	//-/   : door wall default orientation  
	//__
	public void generateGridMapTilesPerRoom(Dictionary<Vector2I, GridMapTile> tiles, RoomPlacement room)
	{
		var globalRoomPlacement = map.getRoomGlobalPlacement(room.uniqueId);
		var roomRect =  globalRoomPlacement.getRect();
		foreach (var border in MathUtils.Functions.getBorders(roomRect.Size))
		{
			var pos = roomRect.Position + border;

			if (tiles.ContainsKey(pos))
			{
				continue;
			}

			if (map.getTile(pos).type == MapGenerator.Tile.Type.Door)
			{
				var rotationId = 0;
				if (border.X == 0)
				{
					rotationId = 3;
				}
				else if (border.X == roomRect.Size.X-1)
				{
					rotationId = 1;
				}
				else if (border.Y == 0)
				{
					rotationId = 0;
				}
				else if (border.Y == roomRect.Size.Y-1)
				{
					rotationId = 2;
				}
				tiles[pos] = new GridMapTile{type = GridMapTile.Type.Door, rotationId = rotationId};
				continue;
			}

			if (map.getTile(pos).type == MapGenerator.Tile.Type.Wall)
			{
				var rotationId = 0;
				if (MathUtils.Functions.isOnCorner(border, roomRect.Size))
				{
					if (border.X == 0 && border.Y == 0)
					{
						rotationId = 0;
					}
					else if (border.X == roomRect.Size.X-1 && border.Y == 0)
					{
						rotationId = 1;
					}
					else if (border.Y == roomRect.Size.Y-1 && border.X == 0)
					{
						rotationId = 3;
					}
					else if (border.Y == roomRect.Size.Y-1 && border.X == roomRect.Size.X-1)
					{
						rotationId = 2;
					}
					tiles[pos] = new GridMapTile{type = GridMapTile.Type.Corner, rotationId = rotationId};
					continue;
					
				}
				if (border.X == 0)
				{
					rotationId = 3;
				}
				else if (border.X == roomRect.Size.X-1)
				{
					rotationId = 1;
				}
				else if (border.Y == 0)
				{
					rotationId = 0;
				}
				else if (border.Y == roomRect.Size.Y-1)
				{
					rotationId = 2;
				}
				tiles[pos] = new GridMapTile{type = GridMapTile.Type.StraightWall, rotationId = rotationId};
				continue;
			}
		}
		var innerRect = globalRoomPlacement.getInsideRect();
		foreach (var pos in MathUtils.Functions.enumerateSize(innerRect.Position, innerRect.Size))
		{
			if (tiles.ContainsKey(pos))
			{
				continue;
			}
			tiles[pos] = new GridMapTile{type = GridMapTile.Type.Ground};
		}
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
		foreach (var pos in map.iterateMap())
		{
			var tile = map.getTile(pos);
			var room = map.getRoomPlacement(tile.roomId);
			if (room == null)
			{
				continue;
			}
			var roomType = room.Value.roomType;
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

					gridMap.SetCellItem(cell, groundItemBlueprintId);
					break;
				case MapGenerator.Tile.Type.Ground:
					var finalId = groundItemBlueprintId;
					if (!string.IsNullOrEmpty(roomType.roomThemeName))
					{
						var id = gridMap.MeshLibrary.FindItemByName($"{floorItemNamPrefix}{roomType.roomThemeName}");
						if (id != -1)
						{
							finalId = id;
						}
					}
					
					gridMap.SetCellItem(cell, finalId);

					break;
				case MapGenerator.Tile.Type.Wall:
					gridMap.SetCellItem(cell, wallItemBluePrintId);
					break;
			}
		}
	}
}
