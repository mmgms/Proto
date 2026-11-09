
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathUtils;
namespace MapGenerator;

public struct Tile
{
	public enum Type {Free, Ground, Wall, Door, }

	public Type type;
	public int roomId = -1;

	public Tile()
	{
	}
}
public class Map
{
	
	public Dictionary<Vector2I, Tile> tiles = [];

	public Tile getTile(Vector2I pos)
	{
		if (!tiles.TryGetValue(pos, out Tile value))
		{
			return new Tile{type = Tile.Type.Free};
		}
		return value;
	}

	public void setTile(Vector2I pos, Tile tile)
	{
		tiles[pos] = tile;
	}

	public Vector2I getTl()
	{
		var minX = tiles.Keys.MinBy((pos) => pos.X).X;
		var minY = tiles.Keys.MinBy((pos) => pos.Y).Y;

		return new Vector2I(minX, minY);
	}

	
	public Vector2I getBr()
	{
		var maxX = tiles.Keys.MaxBy((pos) => pos.X).X;
		var maxY = tiles.Keys.MaxBy((pos) => pos.Y).Y;

		return new Vector2I(maxX, maxY);
	}

	public Vector2I getSize()
	{
		return getBr() - getTl() + Vector2I.One;
	}

	public IEnumerable<Vector2I> iterateMap()
	{
		var size = getSize();
		var tl = getTl();

		foreach (var y in Enumerable.Range(0, size.Y))
		{
			foreach (var x in Enumerable.Range(0, size.X))
			{
				yield return tl + new Vector2I(x, y);	
			}
		}
	}

	public String getRepr(bool showRoomId = false)
	{
		var s = "";
		var size = getSize();
		var tl = getTl();

		foreach (var y in Enumerable.Range(0, size.Y))
		{
			s += $"{y:0000}: ";
			foreach (var x in Enumerable.Range(0, size.X))
			{
				var pos = tl + new Vector2I(x, y);
				var tile = getTile(pos);
				switch (tile.type)
				{
					case Tile.Type.Free:
						s += " ";
						break;
					case Tile.Type.Ground:
						s += (showRoomId && tile.roomId != -1) ? tile.roomId : "_";
						break;
					case Tile.Type.Wall:
						s += "#";
						break;
					case Tile.Type.Door:
						s += "/";
						break;
				}
				s += " ";
			}
			s += "\n";
		}

		return s;
	}

	public Vector2I? getPositionInRoom(int roomid)
	{
		foreach (var pos in iterateMap())
		{
			var tile = getTile(pos);
			if (tile.type == Tile.Type.Ground && tile.roomId == roomid)
			{
				return pos;
			}
		}
		return null;
	}

	private int currRoomId;
	public int addRoomRect(Vector2I tl, Vector2I size, bool keep=false, int mergeWith=-1)
	{
		var id = currRoomId;
		if (mergeWith != -1)
		{
			id = mergeWith;
		}
		else
		{
			currRoomId += 1;
		}
		foreach (var x in Enumerable.Range(0, size.X))
		{
			foreach (var y in Enumerable.Range(0, size.Y))
			{
				var pos = tl + new Vector2I(x, y);
				if (keep && getTile(pos).type != Tile.Type.Free)
				{
					continue;
				}
				setTile(pos, new Tile{type = Tile.Type.Ground, roomId = id});
			}
		}

		foreach(var border in Funtions.getBorders(size))
		{
			var pos = tl + border;
			setTile(pos, getTile(pos) with {type = Tile.Type.Wall, roomId = id});
		}

		if(mergeWith != -1)
		{
			var wallsToRemove = new List<Vector2I>();
			foreach(var border in Funtions.getBorders(size))
			{
				var pos = tl + border;
				if (getNeigh(pos).Count((x) => x.type == Tile.Type.Ground && x.roomId==id) > 1)
				{
					wallsToRemove.Add(pos);
				}
			}

			foreach (var wallPos in wallsToRemove)
			{
				
				setTile(wallPos, getTile(wallPos) with {type = Tile.Type.Ground});
			}
		}
		return id;
	}

	private IEnumerable<Tile> getNeigh(Vector2I pos)
	{
		return Funtions.getNeighbours4(pos).Select((x) => getTile(x));
	}

	public void addDoor(int from, int to)
	{
		var size = getSize();
		var tl = getTl();

		foreach (var y in Enumerable.Range(0, size.Y))
		{
			foreach (var x in Enumerable.Range(0, size.X))
			{
				var pos = tl + new Vector2I(x, y);
				if (getNeigh(pos).Any((x) => x.type == Tile.Type.Ground && x.roomId == from) &&
					getNeigh(pos).Any((x) => x.type == Tile.Type.Ground && x.roomId == to))
				{
					setTile(pos, getTile(pos) with {type = Tile.Type.Door});
					return;
				}
			}	
		}	
	}
}