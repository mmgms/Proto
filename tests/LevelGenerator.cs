using DataStructures;
using Godot;
using MapGenerator3D;
using MathUtils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public struct NpcSpawn
{
	public Transform2D transform;
	public AiController.IdleMode idleMode;
	public Definitions.KeyId? keyId = null;
	public Definitions.NpcType npcType = Definitions.NpcType.Guard;

	public NpcSpawn()
	{
	}
}

public struct NpcSpawn3D
{
	public Transform3D transform;
	public AiController.IdleMode idleMode;
	public Definitions.KeyId? keyId = null;
	public Definitions.NpcType npcType = Definitions.NpcType.Guard;

	public NpcSpawn3D()
	{
	}

}
public class SpawnInfo
{
	public Vector2I playerSpawn;

	public List<NpcSpawn> npcSpawns = [];
	public List<(ItemId, Vector2I)> itemSpawns=[];
	public List<(RoomObjectId, Transform2D)> objectSpawns=[];

	public Dictionary<Vector2I, Definitions.KeyId> lockedDoors = [];
}

public class SpawnInfo3D
{
	public Vector3I playerSpawn;

	public List<NpcSpawn3D> npcSpawns = [];
	public List<(ItemId, Vector3I)> itemSpawns=[];
	public List<(RoomObjectId, Transform3D, Vector3I)> objectSpawns=[];

	public Dictionary<Vector3I, Definitions.KeyId> lockedDoors = [];
}

public class LevelGenerator
{
	public Map map;
	private SpawnInfo3D spawns;

	private int groundItemBlueprintId = 1;
	private int wallItemBluePrintId = 0;
	private int ceilItemBluePrintId = 171;

	private String floorItemNamPrefix = "floor_";
	private String wallItemNamPrefix = "wall_";
	private String ceilingItemNamPrefix = "ceil_";

	private Func<String, RoomTheme> findRoomTheme;
	private Action<ItemId, Vector3> spawnItemAction;
	private Action<RoomObjectId, Transform3D, Vector3I> spawnRoomObjectAction;
	private Func<RoomObjectId, RoomObject> getRoomObjectById;
	private Action<Transform3D> spawnPlayerAction;
	private Action<Definitions.NpcType, Transform3D, AiController.IdleMode, Definitions.KeyId?> spawnNpcAction;
	private Action<Transform3D, Vector3, Definitions.KeyId?> spawnDoorAction;
	private Action<GridMapTile.Type, Vector3I, int> spawnMiniMapTile;

	public LevelGenerator(
		Func<String, RoomTheme> findRoomTheme, 
		Action<ItemId, Vector3> spawnItemAction,
		Action<Transform3D> spawnPlayerAction, 
		Action<Definitions.NpcType, Transform3D, AiController.IdleMode, Definitions.KeyId?> spawnNpcAction,
		Action<Transform3D, Vector3, Definitions.KeyId?> spawnDoorAction,
		Action<GridMapTile.Type, Vector3I, int> spawnMiniMapTile, 
		Action<RoomObjectId, Transform3D, Vector3I> spawnRoomObjectAction,
		Func<RoomObjectId, RoomObject> getRoomObjectById
		)
	{
		this.findRoomTheme = findRoomTheme;
		this.spawnItemAction = spawnItemAction;
		this.spawnPlayerAction = spawnPlayerAction;
		this.spawnNpcAction = spawnNpcAction;
		this.spawnDoorAction = spawnDoorAction;
		this.spawnMiniMapTile = spawnMiniMapTile;
		this.spawnRoomObjectAction = spawnRoomObjectAction;
		this.getRoomObjectById = getRoomObjectById;
	}

	public void updateMeshLibrary(List<RoomTheme> themes, Mesh floorMesh, MeshLibrary meshLibrary)
	{
		
		foreach (var theme in themes)
		{
			var resName = GenericUtils.Files.getFileNameOfResource(theme);
			var floorName = $"{floorItemNamPrefix}{resName}";
			var ceilName = $"{ceilingItemNamPrefix}{resName}";
			if (theme.floorMaterial != null)
			{
				createMeshLibraryItemFromBP(floorName, theme.floorMaterial, groundItemBlueprintId, meshLibrary);
			}
			if (theme.ceilingMaterial != null)
			{
				createMeshLibraryItemFromBP(ceilName, theme.ceilingMaterial, ceilItemBluePrintId, meshLibrary);
			}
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

	private Dictionary<Vector3I, GridMapTile> tiles;

	private int floorHeight;
	public async Task generate(Random random, int floorHeight)
	{
		map = new Map();
		spawns = await MapDefinitionsTests3D.test(random, map, getRoomObjectById);

		tiles = iterateMapAndGenerateTiles(map);

		this.floorHeight = floorHeight;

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
				return "=";
			}
			if (tile.type == GridMapTile.Type.Door)
			{
				if (tile.rotationId == 0)
				{
					return "-";
				} 
				if (tile.rotationId == 3)
				{
					return "|";
				} 
				if (tile.rotationId == 2)
				{
					return "_";
				} 
				if (tile.rotationId == 1)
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
				if (tile.rotationId == 3)
				{
					return "\u2502";
				} 
				if (tile.rotationId == 2)
				{
					return "\u2500";
				} 
				if (tile.rotationId == 1)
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
				if (tile.rotationId == 3)
				{
					return "\u2510";
				} 
				if (tile.rotationId == 2)
				{
					return "\u2518";
				} 
				if (tile.rotationId == 1)
				{
					return "\u2514";
				} 
				return " ";
			}
			return tile.type.ToString()[0].ToString();
		}, true));	


	}

	private float doorThickness = 0.15f;

	public void spawnMeshesForGridMapTiles(Random random, GridMap gridMap)
	{
		foreach (var (pos, tile) in tiles)
		{
			var room = map.getRoomPlacement(tile.roomId);
			if (room == null)
			{
				continue;
			}
			var roomType = room.Value.roomType;
			var theme = findRoomTheme(roomType.roomThemeName);

			var cell = new Vector3I(pos.X, pos.Z*floorHeight, pos.Y);
			var finalIdFloor = groundItemBlueprintId;
			var finalIdCeil = ceilItemBluePrintId;
			
			if (!string.IsNullOrEmpty(roomType.roomThemeName))
			{
				var name = $"{floorItemNamPrefix}{roomType.roomThemeName}";
				var idFloor = gridMap.MeshLibrary.FindItemByName($"{floorItemNamPrefix}{roomType.roomThemeName}");
				if (idFloor != -1)
				{
					finalIdFloor = idFloor;
				}

				var idCeil = gridMap.MeshLibrary.FindItemByName($"{ceilingItemNamPrefix}{roomType.roomThemeName}");
				if (idCeil != -1)
				{
					finalIdCeil = idCeil;
				}
			}
		
			if (tile.hasFloor)
			{
				gridMap.SetCellItem(cell, finalIdFloor);
			}
			if (!theme.hideCeiling)
			{
				if (tile.hasCeiling)
				{
					gridMap.SetCellItem(cell + Vector3I.Up*floorHeight, finalIdCeil);
				}
			}

			switch (tile.type)
			{
				case GridMapTile.Type.Corner:
					spawnCornerWall(gridMap.GetParent() as Node3D, tile, pos, cell);
					break;
				case GridMapTile.Type.Window:
					spawnWindowWall(gridMap.GetParent() as Node3D, tile, pos, cell);
					break;
				case GridMapTile.Type.StraightWall:
					spawnStraightWall(gridMap.GetParent() as Node3D, tile, pos, cell);
					break;
				case GridMapTile.Type.Ground:

					break;
				case GridMapTile.Type.Door:
					spawnDoorWall(gridMap.GetParent() as Node3D, tile, pos, cell);
					var origin = Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) - Vector3.Up/2;
					var transform = new Transform3D(Basis.Identity, origin);
					transform = transform.RotatedLocal(Vector3.Up, -MathUtils.Definitions.Rotations[tile.rotationId]);
					Definitions.KeyId? keyId = null;
					if (spawns.lockedDoors.TryGetValue(pos, out Definitions.KeyId value))
					{
						keyId = value;
					} 
					spawnDoorAction(transform, new Vector3(1, doorHeight, doorThickness), keyId);
					break;
			}
		}
	}

	public void spawnMiniMapTiles()
	{
		foreach (var (pos, tile) in tiles)
		{
			var room = map.getRoomPlacement(tile.roomId);
			if (room == null)
			{
				continue;
			}
			var roomType = room.Value.roomType;
			spawnMiniMapTile(tile.type, pos, tile.rotationId);
			
		}
	}

	private float wallHeight = 3;
	private float wallThickness = 0.2f;

	private MeshInstance3D getOuterSWMesh(Material material)
	{
		var meshInstance = new MeshInstance3D();
		meshInstance.MaterialOverride = material;

		var mesh = new QuadMesh();
		mesh.Size = new Vector2(1, wallHeight);
		mesh.FlipFaces = true;
		meshInstance.Mesh = mesh;

		meshInstance.Position = new Vector3(0, wallHeight/2, -0.5f);

		return meshInstance;
	}


	private float doorHeight = 2.3f;
	private float windowHeightTop = 2.6f;
	private float windowHeightBottom = 1.0f;

	private MeshInstance3D getOuterDWMesh(Material material)
	{
		var meshInstance = new MeshInstance3D();
		meshInstance.MaterialOverride = material;

		var mesh = new QuadMesh();
		mesh.Size = new Vector2(1, wallHeight-doorHeight);
		mesh.FlipFaces = true;
		meshInstance.Mesh = mesh;

		meshInstance.Position = new Vector3(0, (wallHeight + doorHeight)/2, -0.5f);

		return meshInstance;
	}
	
	private MeshInstance3D getInnerDWMesh(Material material)
	{
		var meshInstance = new MeshInstance3D();
		meshInstance.MaterialOverride = material;

		var mesh = new QuadMesh();
		mesh.Size = new Vector2(1, wallHeight-doorHeight);
		mesh.FlipFaces = false;
		meshInstance.Mesh = mesh;

		meshInstance.Position = new Vector3(0, (wallHeight + doorHeight)/2, -0.5f+wallThickness);

		return meshInstance;
	}	

	private Node3D getBorderDWMesh(Material material)
	{
		var parent = new Node3D();

		var miTop = new MeshInstance3D();
		miTop.MaterialOverride = material;

		var mesh = new QuadMesh();
		mesh.Size = new Vector2(1, wallThickness);
		mesh.FlipFaces = true;
		mesh.Orientation = PlaneMesh.OrientationEnum.Y;
		miTop.Mesh = mesh;
		miTop.Position = new Vector3(0, doorHeight, -0.5f+wallThickness/2);

		var miLeft = new MeshInstance3D();
		miLeft.MaterialOverride = material;

		var meshL = new QuadMesh();
		meshL.Size = new Vector2(wallThickness, doorHeight);
		meshL.FlipFaces = false;
		meshL.Orientation = PlaneMesh.OrientationEnum.X;
		miLeft.Mesh = meshL;
		miLeft.Position = new Vector3(-0.5f, doorHeight/2, -0.5f+wallThickness/2);
		
		var miRight = new MeshInstance3D();
		miRight.MaterialOverride = material;

		var meshR = new QuadMesh();
		meshR.Size = new Vector2(wallThickness, doorHeight);
		meshR.FlipFaces = true;
		meshR.Orientation = PlaneMesh.OrientationEnum.X;
		miRight.Mesh = meshR;
		miRight.Position = new Vector3(0.5f, doorHeight/2, -0.5f+wallThickness/2);

		parent.AddChild(miTop);
		parent.AddChild(miLeft);
		parent.AddChild(miRight);

		return parent;
	}	

	private Node3D getOuterWWMesh(Material material, bool flipFaces=true, float thickness=0)
	{
		var parent = new Node3D();

		var meshInstanceTop = new MeshInstance3D();
		meshInstanceTop.MaterialOverride = material;

		var meshTop = new QuadMesh();
		meshTop.Size = new Vector2(1, wallHeight-windowHeightTop);
		meshTop.FlipFaces = flipFaces;
		meshInstanceTop.Mesh = meshTop;

		meshInstanceTop.Position = new Vector3(0, (wallHeight + windowHeightTop)/2, -0.5f+thickness);

		var meshInstanceBottom = new MeshInstance3D();
		meshInstanceBottom.MaterialOverride = material;

		var meshBottom = new QuadMesh();
		meshBottom.Size = new Vector2(1, windowHeightBottom);
		meshBottom.FlipFaces = flipFaces;
		meshInstanceBottom.Mesh = meshBottom;

		meshInstanceBottom.Position = new Vector3(0, windowHeightBottom/2, -0.5f+thickness);

		parent.AddChild(meshInstanceTop);
		parent.AddChild(meshInstanceBottom);

		return parent;
	}

	private Node3D getInnerWWMesh(Material material)
	{
		return getOuterWWMesh(material, false, wallThickness);
	}	

	private Node3D getBorderWWMesh(Material material)
	{
		var parent = new Node3D();

		var miTop = new MeshInstance3D();
		miTop.MaterialOverride = material;

		var mesh = new QuadMesh();
		mesh.Size = new Vector2(1, wallThickness);
		mesh.FlipFaces = true;
		mesh.Orientation = PlaneMesh.OrientationEnum.Y;
		miTop.Mesh = mesh;
		miTop.Position = new Vector3(0, windowHeightTop, -0.5f+wallThickness/2);

		var miLeft = new MeshInstance3D();
		miLeft.MaterialOverride = material;

		var meshL = new QuadMesh();
		meshL.Size = new Vector2(wallThickness, windowHeightTop);
		meshL.FlipFaces = false;
		meshL.Orientation = PlaneMesh.OrientationEnum.X;
		miLeft.Mesh = meshL;
		miLeft.Position = new Vector3(-0.5f, windowHeightTop/2, -0.5f+wallThickness/2);
		
		var miRight = new MeshInstance3D();
		miRight.MaterialOverride = material;

		var meshR = new QuadMesh();
		meshR.Size = new Vector2(wallThickness, windowHeightTop);
		meshR.FlipFaces = true;
		meshR.Orientation = PlaneMesh.OrientationEnum.X;
		miRight.Mesh = meshR;
		miRight.Position = new Vector3(0.5f, windowHeightTop/2, -0.5f+wallThickness/2);

		parent.AddChild(miTop);
		parent.AddChild(miLeft);
		parent.AddChild(miRight);

		return parent;
	}	

	private MeshInstance3D getInnerSWMesh(Material material)
	{
		var meshInstance = new MeshInstance3D();
		meshInstance.MaterialOverride = material;

		var mesh = new QuadMesh();
		mesh.Size = new Vector2(1, wallHeight);
		mesh.FlipFaces = false;
		meshInstance.Mesh = mesh;

		meshInstance.Position = new Vector3(0, wallHeight/2, -0.5f+wallThickness);

		return meshInstance;
	}

	private Node3D getInnerCWMesh(Material material)
	{
		var meshInstanceTop = new MeshInstance3D();
		meshInstanceTop.MaterialOverride = material;

		var meshTop = new QuadMesh();
		meshTop.Size = new Vector2(1, wallHeight);
		meshTop.FlipFaces = false;
		meshInstanceTop.Mesh = meshTop;

		meshInstanceTop.Position = new Vector3(0, wallHeight/2, -0.5f + wallThickness);

		var meshInstanceLeft = new MeshInstance3D();
		meshInstanceLeft.MaterialOverride = material;

		var meshLeft = new QuadMesh();
		meshLeft.Size = new Vector2(1, wallHeight);
		meshLeft.FlipFaces = false;
		meshLeft.Orientation = PlaneMesh.OrientationEnum.X;
		meshInstanceLeft.Mesh = meshLeft;

		meshInstanceLeft.Position = new Vector3(-0.5f+wallThickness, wallHeight/2, 0);

		var parent = new Node3D();
		parent.AddChild(meshInstanceTop);
		parent.AddChild(meshInstanceLeft);

		return parent;
	}

	private MeshInstance3D getLeftCWMesh(Material material)
	{
		var meshInstance = new MeshInstance3D();
		meshInstance.MaterialOverride = material;

		var mesh = new QuadMesh();
		mesh.Size = new Vector2(1, wallHeight);
		mesh.FlipFaces = true;
		mesh.Orientation = PlaneMesh.OrientationEnum.X;
		meshInstance.Mesh = mesh;

		meshInstance.Position = new Vector3(-0.5f, wallHeight/2, 0);

		return meshInstance;
	}

	private Node3D getCollisionForStraightWall()
	{
		var parent = new Node3D();
		var collShape = new CollisionShape3D();
		var staticBody = new StaticBody3D();
		var boxShape = new BoxShape3D();
		boxShape.Size = new Vector3(1, wallHeight, wallThickness);

		collShape.Shape = boxShape;
		collShape.Position = new Vector3(0, wallHeight/2, 0);

		staticBody.AddChild(collShape);
		staticBody.Position = new Vector3(0, 0, -0.5f+wallThickness/2);

		parent.AddChild(staticBody);

		return parent;
	}

	private Node3D getCollisionForCornerWall()
	{
		var parent = new Node3D();
		var topCollision = getCollisionForStraightWall();
		var leftCollision = getCollisionForStraightWall();
		parent.AddChild(topCollision);
		parent.AddChild(leftCollision);
		leftCollision.RotateY(Mathf.Pi/2);

		return parent;
	}

	private Node3D getCollisionForDoorWall()
	{
		var parent = new Node3D();
		var collShape = new CollisionShape3D();
		var staticBody = new StaticBody3D();
		var boxShape = new BoxShape3D();
		boxShape.Size = new Vector3(1, wallHeight-doorHeight, wallThickness);

		collShape.Shape = boxShape;
		collShape.Position = new Vector3(0, (wallHeight + doorHeight)/2, 0);

		staticBody.AddChild(collShape);
		staticBody.Position = new Vector3(0, 0, -0.5f+wallThickness/2);

		parent.AddChild(staticBody);

		return parent;
	}
	private Node3D getCollisionForWindowWall()
	{
		var parent = new Node3D();
		var collShape = new CollisionShape3D();
		var staticBody = new StaticBody3D();
		var boxShape = new BoxShape3D();
		boxShape.Size = new Vector3(1, wallHeight-windowHeightTop, wallThickness);

		collShape.Shape = boxShape;
		collShape.Position = new Vector3(0, (wallHeight + windowHeightTop)/2, 0);

		staticBody.AddChild(collShape);
		staticBody.Position = new Vector3(0, 0, -0.5f+wallThickness/2);

		parent.AddChild(staticBody);

		var collShapeBottom = new CollisionShape3D();
		var staticBodyBottom = new StaticBody3D();
		var boxShapeBottom = new BoxShape3D();
		boxShapeBottom.Size = new Vector3(1, windowHeightBottom, wallThickness);

		collShapeBottom.Shape = boxShapeBottom;
		collShapeBottom.Position = new Vector3(0, windowHeightBottom/2, 0);

		staticBodyBottom.AddChild(collShapeBottom);
		staticBodyBottom.Position = new Vector3(0, 0, -0.5f+wallThickness/2);

		parent.AddChild(staticBodyBottom);

		return parent;
	}

	private void spawnStraightWall(Node3D parent, GridMapTile tile, Vector3I pos, Vector3I cell)
	{
		var parentNode = new Node3D();
		parentNode.Position = Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) - Vector3.Up / 2;

		var outerRoomOffset = Functions.rotateVec2I(Vector2I.Up, tile.rotationId);
		var mtileOuter = map.getTile(pos + new Vector3I(outerRoomOffset.X, outerRoomOffset.Y, 0));

		var room = map.getRoomPlacement(tile.roomId).Value;
		var roomOuter = map.getRoomPlacement(mtileOuter.roomId);

		RoomTheme roomThemeOuter = findRoomThemeForOuterRoom(room, roomOuter);

		var roomThemeInner = findRoomTheme(room.roomType.roomThemeName);

		var inner = getInnerSWMesh(roomThemeInner.wallMaterial);
		var outer = getOuterSWMesh(roomThemeOuter.wallMaterial);
		parentNode.AddChild(outer);
		parentNode.AddChild(inner);

		var coll = getCollisionForStraightWall();
		parentNode.AddChild(coll);
		parent.AddChild(parentNode);

		parentNode.RotateY(-MathUtils.Definitions.Rotations[tile.rotationId]);
	}

	private RoomTheme findRoomThemeForOuterRoom(RoomPlacement room, RoomPlacement? roomOuter)
	{
		var roomThemeOuter = findRoomTheme("");
		if (roomOuter != null)
		{
			var isOutside = roomOuter.Value.roomType.isOutside;
			if (!isOutside)
			{
				roomThemeOuter = findRoomTheme(roomOuter.Value.roomType.roomThemeName);
			}
			else
			{
				if (room.parentId != -1)
				{

					var parentRoom = map.getRoomPlacement(room.parentId).Value;
					if (!parentRoom.roomType.isOutside)
					{	
						roomThemeOuter = findRoomTheme(parentRoom.roomType.roomThemeName);
					}
					else
					{
						return findRoomTheme(room.roomType.roomThemeName);
					}
				}
				else
				{
					return findRoomTheme(room.roomType.roomThemeName);
				}
			}
		}

		return roomThemeOuter;
	}


	private void spawnCornerWall(Node3D parent, GridMapTile tile, Vector3I pos, Vector3I cell)
	{
		var parentNode = new Node3D();
		parentNode.Position = Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One)-Vector3.Up/2;
		
		var topRoomOffset = Functions.rotateVec2I(Vector2I.Up, tile.rotationId);
		var mtileTop = map.getTile(pos+new Vector3I(topRoomOffset.X, topRoomOffset.Y, 0));
		var roomTop = map.getRoomPlacement(mtileTop.roomId);

		var leftRoomOffset = Functions.rotateVec2I(Vector2I.Left, tile.rotationId);
		var mtileleft = map.getTile(pos+new Vector3I(leftRoomOffset.X, leftRoomOffset.Y, 0));
		var roomleft = map.getRoomPlacement(mtileleft.roomId);
		var room = map.getRoomPlacement(tile.roomId).Value;
		var roomThemeInner = findRoomTheme(room.roomType.roomThemeName);

		var roomThemeTop = findRoomThemeForOuterRoom(room, roomTop);

		var roomThemeleft = findRoomThemeForOuterRoom(room, roomleft);

		var topMesh = getOuterSWMesh(roomThemeTop.wallMaterial);
		var leftMesh = getLeftCWMesh(roomThemeleft.wallMaterial);
		var inner = getInnerCWMesh(roomThemeInner.wallMaterial);

		parentNode.AddChild(topMesh);
		parentNode.AddChild(leftMesh);
		parentNode.AddChild(inner);

		var collision = getCollisionForCornerWall();
		parentNode.AddChild(collision);
		parent.AddChild(parentNode);

		parentNode.RotateY(-MathUtils.Definitions.Rotations[tile.rotationId]);
	}

	private void spawnDoorWall(Node3D parent, GridMapTile tile, Vector3I pos, Vector3I cell)
	{
		var parentNode = new Node3D();
		parentNode.Position = Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One)-Vector3.Up/2;
		
		var topRoomOffset = Functions.rotateVec2I(Vector2I.Up, tile.rotationId);
		var mtileTop = map.getTile(pos+new Vector3I(topRoomOffset.X, topRoomOffset.Y, 0));
		var roomTop = map.getRoomPlacement(mtileTop.roomId);
		var room = map.getRoomPlacement(tile.roomId).Value;
		var roomThemeInner = findRoomTheme(room.roomType.roomThemeName);

		var roomThemeTop = findRoomThemeForOuterRoom(room, roomTop);


		var topMesh = getOuterDWMesh(roomThemeTop.wallMaterial);
		var inner = getInnerDWMesh(roomThemeInner.wallMaterial);
		var border = getBorderDWMesh(roomThemeInner.wallMaterial);

		parentNode.AddChild(topMesh);
		parentNode.AddChild(inner);
		parentNode.AddChild(border);

		var collision = getCollisionForDoorWall();
		parentNode.AddChild(collision);

		parent.AddChild(parentNode);

		parentNode.RotateY(-MathUtils.Definitions.Rotations[tile.rotationId]);
	}

	private void spawnWindowWall(Node3D parent, GridMapTile tile, Vector3I pos, Vector3I cell)
	{
		var parentNode = new Node3D();
		parentNode.Position = Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One)-Vector3.Up/2;
		
		var topRoomOffset = Functions.rotateVec2I(Vector2I.Up, tile.rotationId);
		var mtileTop = map.getTile(pos+new Vector3I(topRoomOffset.X, topRoomOffset.Y, 0));
		var roomTop = map.getRoomPlacement(mtileTop.roomId);
		var room = map.getRoomPlacement(tile.roomId).Value;
		var roomThemeInner = findRoomTheme(room.roomType.roomThemeName);

		var roomThemeTop = findRoomThemeForOuterRoom(room, roomTop);


		var topMesh = getOuterWWMesh(roomThemeTop.wallMaterial);
		var inner = getInnerWWMesh(roomThemeInner.wallMaterial);
		var border = getBorderWWMesh(roomThemeInner.wallMaterial);

		parentNode.AddChild(topMesh);
		parentNode.AddChild(inner);
		parentNode.AddChild(border);

		var collision = getCollisionForWindowWall();
		parentNode.AddChild(collision);

		parent.AddChild(parentNode);

		parentNode.RotateY(-MathUtils.Definitions.Rotations[tile.rotationId]);
	}


	public struct GridMapTile
	{
		public enum Type {Ground, Corner, StraightWall, Door, Ceiling, Window}
		public Type type; 
		public int roomId;
		public int rotationId;

		public bool hasCeiling; 
		public bool hasFloor; 
	}

	public Dictionary<Vector3I, GridMapTile> iterateMapAndGenerateTiles(Map map)
	{
		var tiles = new Dictionary<Vector3I, GridMapTile>();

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
	public void generateGridMapTilesPerRoom(Dictionary<Vector3I, GridMapTile> tiles, RoomPlacement room)
	{
		if (room.roomType.isObject)
		{
			return;
		}
		if (findRoomTheme(room.roomType.roomThemeName).spawnWalls == false)
		{
			return;
		}

		var globalRoomPlacement = map.getRoomGlobalPlacement(room.uniqueId);
		var roomRect =  globalRoomPlacement.getRect();

		foreach (var zoffset in Enumerable.Range(0, globalRoomPlacement.finalHeight))
		{
			
			foreach (var border in Functions.getBorders(roomRect.Size))
			{
				var posXY = roomRect.Position + border;
				var pos = new Vector3I(posXY.X, posXY.Y, globalRoomPlacement.zStart+zoffset);

				if (tiles.ContainsKey(pos))
				{
					continue;
				}

				if (map.getTile(pos).type == MapGenerator3D.Tile.Type.Door)
				{
					var rotationId = 0;
					if (border.X == 0)
					{
						rotationId = 1;
					}
					else if (border.X == roomRect.Size.X-1)
					{
						rotationId = 3;
					}
					else if (border.Y == 0)
					{
						rotationId = 0;
					}
					else if (border.Y == roomRect.Size.Y-1)
					{
						rotationId = 2;
					}
					tiles[pos] = new GridMapTile{
						type = GridMapTile.Type.Door, 
						rotationId = rotationId, 
						roomId=room.uniqueId, 
						hasCeiling = zoffset == globalRoomPlacement.finalHeight-1,
						hasFloor = zoffset == 0};
					continue;
				}

				if (map.getTile(pos).type == MapGenerator3D.Tile.Type.Window)
				{
					var rotationId = 0;
					if (border.X == 0)
					{
						rotationId = 1;
					}
					else if (border.X == roomRect.Size.X-1)
					{
						rotationId = 3;
					}
					else if (border.Y == 0)
					{
						rotationId = 0;
					}
					else if (border.Y == roomRect.Size.Y-1)
					{
						rotationId = 2;
					}
					tiles[pos] = new GridMapTile{
						type = GridMapTile.Type.Window, 
						rotationId = rotationId, 
						roomId=room.uniqueId, 
						hasCeiling = zoffset == globalRoomPlacement.finalHeight-1,
						hasFloor = zoffset == 0};
					continue;
				}

				if (map.getTile(pos).type == MapGenerator3D.Tile.Type.Wall)
				{
					var rotationId = 0;
					if (Functions.isOnCorner(border, roomRect.Size))
					{
						if (border.X == 0 && border.Y == 0)
						{
							rotationId = 0;
						}
						else if (border.X == roomRect.Size.X-1 && border.Y == 0)
						{
							rotationId = 3;
						}
						else if (border.Y == roomRect.Size.Y-1 && border.X == 0)
						{
							rotationId = 1;
						}
						else if (border.Y == roomRect.Size.Y-1 && border.X == roomRect.Size.X-1)
						{
							rotationId = 2;
						}
						tiles[pos] = new GridMapTile{
							type = GridMapTile.Type.Corner, 
							rotationId = rotationId, 
							roomId=room.uniqueId,
							hasCeiling = zoffset == globalRoomPlacement.finalHeight-1,
							hasFloor = zoffset == 0};
						continue;
						
					}
					if (border.X == 0)
					{
						rotationId = 1;
					}
					else if (border.X == roomRect.Size.X-1)
					{
						rotationId = 3;
					}
					else if (border.Y == 0)
					{
						rotationId = 0;
					}
					else if (border.Y == roomRect.Size.Y-1)
					{
						rotationId = 2;
					}
					tiles[pos] = new GridMapTile{
						type = GridMapTile.Type.StraightWall, 
						rotationId = rotationId, 
						roomId=room.uniqueId,
						hasCeiling = zoffset == globalRoomPlacement.finalHeight-1,
						hasFloor = zoffset == 0};
					continue;
				}
			}
		}
		var innerRect = globalRoomPlacement.getInsideRect();
		foreach (var posXY in Functions.enumerateSize(innerRect.Position, innerRect.Size))
		{
			var pos = new Vector3I(posXY.X, posXY.Y, globalRoomPlacement.zStart);
			if (tiles.ContainsKey(pos))
			{
				continue;
			}
			tiles[pos] = new GridMapTile{
				type = GridMapTile.Type.Ground, 
				roomId = room.uniqueId,
				hasCeiling = globalRoomPlacement.finalHeight==1,
				hasFloor = true};
		}
		if (globalRoomPlacement.finalHeight > 1)
		{
			foreach (var posXY in Functions.enumerateSize(innerRect.Position, innerRect.Size))
			{
				var pos = new Vector3I(posXY.X, posXY.Y, globalRoomPlacement.zStart+globalRoomPlacement.finalHeight-1);
				if (tiles.ContainsKey(pos))
				{
					continue;
				}
				tiles[pos] = new GridMapTile{
					type = GridMapTile.Type.Ceiling, 
					roomId = room.uniqueId,
					hasCeiling = true};
			}	
		}
	}

	public void spawn(Random random, GridMap gridMap)
	{
		// spawnGridMapAndDoors(gridMap, spawnDoorAction);
		spawnMeshesForGridMapTiles(random, gridMap);
		spawnMiniMapTiles();
		spawnCharactersAndItems();
	}

	private void spawnCharactersAndItems()
	{
		Vector3 pos = getVec3FromMapTileCoord(spawns.playerSpawn);
		spawnPlayerAction(new Transform3D(Basis.Identity, pos));

		foreach (var npcSpawn in spawns.npcSpawns)
		{
			var npcSpawnPos = npcSpawn.transform.Origin;
			Vector3 posNpc = getVec3FromMapTileCoord(Functions.toVec3I(npcSpawnPos));
			spawnNpcAction(
				npcSpawn.npcType,
				new Transform3D(npcSpawn.transform.Basis, posNpc), 
				npcSpawn.idleMode, 
				npcSpawn.keyId);
		}

		foreach (var (id, itemPos) in spawns.itemSpawns)
		{
			Vector3 p = getVec3FromMapTileCoord(itemPos);
			spawnItemAction(id, p);
		}

		foreach (var (id, objTranform, size) in spawns.objectSpawns)
		{
			Vector3 p = getVec3FromMapTileCoord(Functions.toVec3I(objTranform.Origin));
			var transform = new Transform3D(objTranform.Basis, p);
			spawnRoomObjectAction(id, transform, size);
		}

	}

	private Vector3 getVec3FromMapTileCoord(Vector3I coord)
	{
		var cell = new Vector3I(coord.X, coord.Z, coord.Y);
		var pos = Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One) + Vector3.Down / 2;
		return pos with {Y = coord.Z * floorHeight};
	}

}