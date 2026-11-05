using System.Collections.Generic;
using Godot;

public struct Tile
{
	public enum Type {Free, Solid}
	public enum Material {None, Grass, Wood, Stone, Metal}
	public Type type;
	public Material material;
	public bool isLadder;
	public bool isMoss; 
	public bool isRamp;
	public int doorId = -1;
	public Vector3 facingDirection;

	public Tile()
	{
	}
}
public class World
{

	private Dictionary<Vector3I, Tile> tiles;

	public World()
	{
		tiles = [];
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
}