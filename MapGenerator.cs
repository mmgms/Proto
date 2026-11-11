
using System;
using System.Collections.Generic;
using System.Diagnostics;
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
public class Room
{
	public Rect2I rect;
	public bool isHostile;
	public List<CharacterScene.DisguiseType> disguisesAllowed = [];
	
}
public class Map
{
	
	public Dictionary<Vector2I, Tile> tiles = [];
	public Dictionary<int, Room> rooms = [];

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
	public int addRoomRect(Vector2I tl, Vector2I size, bool keep=false, int mergeWith=-1, int relativeToRoom=-1, Vector2I? relVec=null)
	{
		var id = currRoomId;
		if (mergeWith != -1)
		{
			var existingRect = rooms[currRoomId].rect; 
			rooms[currRoomId].rect = existingRect.Merge(new Rect2I(tl, size));
			id = mergeWith;
		}
		else
		{
			if (relativeToRoom != -1)
			{
				Debug.Assert(relVec != null);
				Debug.Assert(rooms.ContainsKey(relativeToRoom), "Room Does not exist.");

				var whichSize = relVec.Value.X >= 0 && relVec.Value.Y >= 0 ? (rooms[relativeToRoom].rect.Size - Vector2I.One) : (size - Vector2I.One);
				tl += rooms[relativeToRoom].rect.Position + relVec.Value * whichSize;
			}
			rooms[currRoomId] = new Room {rect = new Rect2I(tl, size)};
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

	public void connectRoomsWithCorridor(int from, int to, int width=1)
	{
		Debug.Assert(rooms.ContainsKey(from));
		Debug.Assert(rooms.ContainsKey(to));
		Debug.Assert(!rooms[from].rect.Intersects(rooms[to].rect));

		var closestTileFrom = Vector2I.Zero;
		var closestTileTo = Vector2I.Zero;
		var closestDistance = float.PositiveInfinity;
		var roomFrom = rooms[from];
		var roomTo = rooms[to];
		foreach (var tileFrom in Funtions.getBorders(roomFrom.rect.Position, roomFrom.rect.Size))
		{
			if (getTile(tileFrom).roomId != from)
			{
				continue;
			}
			if (getNeigh(tileFrom).Count((x) => x.roomId != from) > 1)
			{
				continue;
			}
			foreach (var tileTo in Funtions.getBorders(roomTo.rect.Position, roomTo.rect.Size))
			{
				if (getTile(tileTo).roomId != to)
				{
					continue;
				}
				if (getNeigh(tileTo).Count((x) => x.roomId != to) > 1)
				{
					continue;
				}
				var distance = Funtions.manhattanDistance(tileFrom, tileTo);
				if (distance < closestDistance)
				{
					closestTileFrom = tileFrom;
					closestTileTo = tileTo;

					closestDistance = distance;
				}
			}
		}

		setTile(closestTileFrom, getTile(closestTileFrom) with {type = Tile.Type.Ground});
		setTile(closestTileTo, getTile(closestTileTo) with {type = Tile.Type.Ground});

		var path = GenericUtils.GraphSearchUtils.AStar(closestTileFrom, closestTileTo, 
			(x) => Funtions.getNeighbours4(x).Where((x) => 
			{
				var t = getTile(x);
				return t.type == Tile.Type.Free || t.type == Tile.Type.Ground;
			}),
			EqualityComparer<Vector2I>.Default,
			(a, b) => Funtions.manhattanDistance(a, b),
			(a, b) => Funtions.manhattanDistance(a, b),
			null, true
			);

		var originalPath = path.Skip(1).SkipLast(1).ToList();
		var expandedPath = expandPath(originalPath);
		var finalPath = expandedPath;
		encloseTilesWithWalls(expandedPath);
		setTile(closestTileFrom, getTile(closestTileFrom) with {type = Tile.Type.Door});
		setTile(closestTileTo, getTile(closestTileTo) with {type = Tile.Type.Door});

	}

	private void encloseTilesWithWalls(List<Vector2I> tiles)
	{
		foreach (var tile in tiles)
		{
			foreach (var neigh in Funtions.getNeighbours8(tile))
			{
				if (!tiles.Contains(neigh) && getTile(neigh).roomId == -1)
				{
					setTile(neigh, getTile(neigh) with {type = Tile.Type.Wall});
				}
			}
		}
	}

	public int addCircularRoom(Vector2I center, int radius)
	{
		var id = currRoomId;
		var tl = center - Vector2I.One * radius;
		var size = Vector2I.One * radius * 2;
		rooms[currRoomId] = new Room {rect = new Rect2I(tl, size)};
		currRoomId += 1;

		foreach (var circlePoint in getCirclePoints(radius))
		{
			var pos = center + circlePoint;
			setTile(pos, getTile(pos) with {type = Tile.Type.Wall, roomId = id});
		}

		var floodFilledPoints = GenericUtils.GraphSearchUtils.FloodFill(center, (x) => Funtions.getNeighbours4(x)
			.Where((n) => getTile(n).type != Tile.Type.Wall));
		
		floodFilledPoints.ForEach((x) => setTile(x, new Tile{type = Tile.Type.Ground, roomId=id}));

		return id;
	}

	public IEnumerable<Vector2I> getCirclePoints(int radius)
	{
		var x = radius;
		var y = 0;
		var p = 1 - radius;
		List<Vector2I> quadrants = [new Vector2I(1, 1),new Vector2I(1, -1),new Vector2I(-1, 1),new Vector2I(-1, -1)];
		while (x >= y)
		{
			foreach (var quadrant in quadrants)
			{
				var j = quadrant.X;
				var k = quadrant.Y;
				yield return new Vector2I(j*x, k*y);
				yield return new Vector2I(k*y, j*x);
			}
			x -= (p > 0 ? 1 : 0); 
			y += 1;
			p += p > 0
					? 1 - 2 * x + 2 * y
					: 1 + 2 * y;
		}
	}

	private List<Vector2I> expandPath(List<Vector2I> path)
	{
		var newPath = new List<Vector2I>();
		var dir = Vector2I.Zero;
		var toExpand = Vector2I.Zero;
		foreach (var i in Enumerable.Range(0, path.Count-1))
		{
			dir = path[i + 1] - path[i];
			newPath.Add(path[i]);
			toExpand = path[i] + new Vector2I(dir.Y, dir.X); 
			if (getTile(toExpand).type != Tile.Type.Wall)
			{
				newPath.Add(toExpand);
			}
		}
		newPath.Add(path.Last());
		
		toExpand = path.Last() + new Vector2I(dir.Y, dir.X); 
		if (getTile(toExpand).type != Tile.Type.Wall)
		{
			newPath.Add(toExpand);
		}
		return newPath;
	}
}