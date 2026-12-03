using System.Collections.Generic;
using Godot;
using MapGenerator3D;

public struct Tile
{
	public enum Type {Free, Solid}
	public enum Material {None, Grass, Wood, Stone, Metal}
	public Type type;
	public Material material;
	public bool isLadder;
	public bool isMoss; 
	public bool isRamp;
	public bool isTopOfRamp;
	public bool isObstacle;
	public int roomId = -1;
	public int doorId = -1;
	public Vector3 facingDirection;

	public Tile()
	{
	}
}

public class World
{

	private Dictionary<Vector3I, Tile> tiles;
	public Dictionary<int, RoomPlacement> rooms;

	public World()
	{
		tiles = [];
		rooms = [];
	}

	public void setTile(Vector3I idx, Tile tile)
	{
		tiles[idx] = tile;
	}

	public Tile getTile(Vector3I idx)
	{
		if (!tiles.TryGetValue(idx, out var val))
		{
			return new Tile();
		}
		return val;
	}
	public RoomPlacement? getRoom(int id)
	{
		if (!rooms.TryGetValue(id, out var val))
		{
			return null;
		}
		return val;
	}
}