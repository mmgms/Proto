using System.Collections.Generic;
using Godot;

public struct Tile
{
	public enum Type {Free, Solid}
	public Type type;
	public bool isLadder; 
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