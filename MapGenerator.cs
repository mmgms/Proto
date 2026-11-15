
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using DataStructures;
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
	public int roomId;
	public int roomTypeId = -1;
	public int roomRotid = 0;
	public Rect2I rect;
	public bool isHostile;
	public List<CharacterScene.DisguiseType> disguisesAllowed = [];	
}

public struct DoorSideConstraint
{
	public enum Type {None, CantPlace, OnlyOnCenter, Interval, ReservedForEntrance, Intervals}
	public Type type;
	public int intervalA;
	public int intervalB;
	public List<(int, int)> intervals;
}

public class RoomType
{
	public int id;
	public String name;
	public Vector2I size;

	public bool isVariableSize;
	public Vector2I minSize;
	public Vector2I maxSize;

	public String debugChar;
	public Dictionary<Vector2I, DoorSideConstraint> doorSideConstraints = [];

	public bool isEntrance;
	public bool isCompound;
	public CompoundRoomPlacement compoundRoomPlacement;


	public RoomType()
	{
		setUnconstraintDoors();
	}

	public RoomType setUnconstraintDoors()
	{
		foreach (var side in MathUtils.Definitions.FourDirections)
		{
			doorSideConstraints[side] = new DoorSideConstraint{type= DoorSideConstraint.Type.None};
		}
		return this;
	}

	public RoomType setConstraintForSide(Vector2I side, DoorSideConstraint.Type constraint, int intervalA=0, int intervalB=0 )
	{
		doorSideConstraints[side] = new DoorSideConstraint{type= constraint, intervalA=intervalA, intervalB=intervalB};
		if (constraint == DoorSideConstraint.Type.ReservedForEntrance)
		{
			isEntrance = true;
		}
		return this;
	}

	public RoomType setIntervalsConstraint(Vector2I side, List<(int, int)> intervals)
	{
		doorSideConstraints[side] = new DoorSideConstraint{type= DoorSideConstraint.Type.Intervals, intervals=intervals};
		return this;
		
	}
}


public struct RoomPlacement
{
	public int instanceId;
	public Vector2I centerOfRotation;
	public RoomType roomType;
	public Vector2I finalSize;
	public int rotationId;

	public Rect2I getRect()
	{
		var size = rotationId % 2 == 0 ? finalSize : new Vector2I(finalSize.Y, finalSize.X);
		var tl = centerOfRotation;
		if (rotationId == 1)
		{
			tl = centerOfRotation - new Vector2I(finalSize.Y-1, 0);
		}
		else if (rotationId == 2)
		{
			tl = centerOfRotation - new Vector2I(finalSize.X-1, finalSize.Y-1);
		}
		else if (rotationId == 3)
		{
			tl = centerOfRotation - new Vector2I(0, finalSize.X-1);
		}
		return new Rect2I(tl, size);
	}

	public void translate(Vector2I amount)
	{
		centerOfRotation += amount;
	}

	public Vector2I getTl()
	{
		return getRect().Position;
	}

	public Rect2I getInsideRect()
	{
		var newrect = getRect().Grow(-1);
		return newrect;
	}

	public Vector2I toLocal(Vector2I pos)
	{
		return Functions.vec2IGlobalToLoc(pos, rotationId, centerOfRotation);
	}

	public bool canPlaceDoorOnSide(Vector2I globalSide, Vector2I pos)
	{
		var side = Functions.vec2IGlobalToLoc(globalSide, rotationId, Vector2I.Zero);
		var constraint = roomType.doorSideConstraints[side];
		var constraintType = constraint.type; 
		if(constraintType == DoorSideConstraint.Type.None)
		{
			return true;
		}
		if(constraintType == DoorSideConstraint.Type.CantPlace)
		{
			return false;
		}
		if(constraintType == DoorSideConstraint.Type.ReservedForEntrance)
		{
			return false;
		}
		if(constraintType == DoorSideConstraint.Type.OnlyOnCenter)
		{
			var localPos = toLocal(pos);
			if (localPos.X > 0 && localPos.X < finalSize.X - 1)
			{
				if (localPos.X == (int)Math.Floor((float)finalSize.X/2))
				{
					return true;
				}
				return false;
			}
			if (localPos.Y > 0 && localPos.Y < finalSize.Y - 1)
			{
				if (localPos.Y == (int)Math.Floor((float)finalSize.Y/2))
				{
					return true;
				}
				return false;
			}
			return false;
		}
		if(constraintType == DoorSideConstraint.Type.Interval)
		{
			var localPos = toLocal(pos);
			if (side == Vector2I.Up || side == Vector2I.Down)
			{
				if (localPos.X >= constraint.intervalA && localPos.X <= constraint.intervalB)
				{
					return true;
				}
				return false;
			}
			if (side == Vector2I.Left || side == Vector2I.Right)
			{
				if (localPos.Y >= constraint.intervalA && localPos.Y <= constraint.intervalB)
				{
					return true;
				}
				return false;
			}
			
		}
		if(constraintType == DoorSideConstraint.Type.Intervals)
		{
			var localPos = toLocal(pos);
			if (side == Vector2I.Up || side == Vector2I.Down)
			{
				foreach (var (a, b) in constraint.intervals)
				{
					if (localPos.X >= a && localPos.X <= b)
					{
						return true;
					}
				}
				return false;
			}
			if (side == Vector2I.Left || side == Vector2I.Right)
			{
				foreach (var (a, b) in constraint.intervals)
				{	
					if (localPos.Y >= a && localPos.Y <= b)
					{
						return true;
					}
				}
				return false;
			}
			
		}
		return false;
	}

}
public struct Connection
{
	public int fromRoomId;
	public int toRoomId;
	public Vector2I relPosInFromRoom;
}

public class CompoundRoomPlacement
{
	public List<RoomPlacement> rooms = [];
	public List<Connection> connections = [];
}

public class RoomPlacementPartialSolution
{
	public List<RoomPlacement> rooms;
	public List<Connection> connections;
	public static RoomPlacementPartialSolution fromRoomPlacement(RoomPlacement roomPlacement)
	{
		var sol = new RoomPlacementPartialSolution();
		sol.rooms = [roomPlacement];
		sol.connections = [];
		return sol;
	}
	public RoomPlacementPartialSolution expandSolution(RoomPlacement roomPlacement, Connection connection)
	{
		var newSol = new RoomPlacementPartialSolution();
		newSol.rooms = rooms.Select((x) => x).ToList();
		newSol.connections = connections.Select((x) => x).ToList();
		newSol.rooms.Add(roomPlacement);
		newSol.connections.Add(connection);
		return newSol;
	}

	public bool areConnected(int roomA, int roomB)
	{
		foreach (var connection in connections)
		{
			if (connection.fromRoomId == roomA && connection.toRoomId == roomB)
			{
				return true;
			}
			if (connection.toRoomId == roomA && connection.fromRoomId == roomB)
			{
				return true;
			}
		}
		return false;
	}

	public bool intersects(RoomPlacement roomPlacement)
	{
		foreach (var existingRoomPlacement in rooms)
		{
			if (existingRoomPlacement.getInsideRect().Intersects(roomPlacement.getRect()))
			{
				return true;
			}
		}
		return false;
	}

	public struct Plane
	{
		public Vector2I origin;
		public Vector2I normal;
	}

	private bool intersectsWithPlane(Rect2I rect, Plane plane)
	{
		if (plane.normal == Vector2I.Left)
		{
			return rect.Position.X <= plane.origin.X;
		}
		if (plane.normal == Vector2I.Right)
		{
			return rect.End.X - 1 >= plane.origin.X;			
		}
		if (plane.normal == Vector2I.Up)
		{
			return rect.Position.Y <= plane.origin.Y;			
		}
		if (plane.normal == Vector2I.Down)
		{
			return rect.End.Y - 1 >= plane.origin.Y;			
		}
		return false;
	}

	private IEnumerable<Plane> getOutsidePlanes()
	{
		foreach (var room in rooms)
		{
			if (!room.roomType.isEntrance)
			{
				continue;
			}
			var plane = planeFromEntranceRoomPlacement(room);
			yield return plane.Value;
		}
		yield break;
	}

	private static Plane? planeFromEntranceRoomPlacement(RoomPlacement room)
	{
		foreach (var side in MathUtils.Definitions.FourDirections)
		{
			if (room.roomType.doorSideConstraints[side].type == DoorSideConstraint.Type.ReservedForEntrance)
			{
				var globalSide = Functions.vec2ILocToGlobal(side, room.rotationId, Vector2I.Zero);
				var roomRect = room.getRect();
				var origin = Map.enumerateSide(roomRect.Position, roomRect.Size, globalSide).First();
				return new Plane
				{
					origin = origin + globalSide,
					normal = globalSide,
				};
			}
		}
		return null;
	}


	public bool intersectsWithEntrancesBoundaries(RoomPlacement roomPlacement)
	{
		var entrances = rooms.Where((x) => x.roomType.isEntrance);
		var boundaryPlanes = getOutsidePlanes().ToList();
		if (roomPlacement.roomType.isEntrance)
		{
			if (roomPlacement.rotationId == 3 && roomPlacement.centerOfRotation == new Vector2I(3, 1))
			{
				
			}
			var plane = planeFromEntranceRoomPlacement(roomPlacement);
			boundaryPlanes.Add(plane.Value);
			foreach (var room in rooms)
			{		
				foreach (var p in boundaryPlanes)
				{
					if (intersectsWithPlane(room.getRect(), p))
					{
						return true;
					}
				}
			}
			return false;
		}
		foreach (var plane in boundaryPlanes)
		{
			if (intersectsWithPlane(roomPlacement.getRect(), plane))
			{
				return true;
			}
		}
	
		return false;
	}
}

public class RoomInstance
{
	public int id;
	public int roomTypeId;
}

public class RoomPlacementProblem
{
	public List<RoomInstance> roomInstances = []; 
	public Graph<int> roomInstancesConnections;

	private Dictionary<(int, int), int> tempInstances = [];
	private int currentInstanceId = 0;

	public void addNode(int roomTypeId, int instanceNumber = 0)
	{
		if (tempInstances.ContainsKey((roomTypeId, instanceNumber)))
		{
			return;
		}
		tempInstances[(roomTypeId, instanceNumber)] = currentInstanceId;
		roomInstances.Add(new RoomInstance
		{
			id = currentInstanceId,
			roomTypeId = roomTypeId,
		});
		currentInstanceId += 1;
	}

	public void connect(int roomTypeIdA, int instanceNumberA, int roomTypeIdB, int instanceNumberB)
	{
		if (roomInstancesConnections == null)
		{
			roomInstancesConnections = new Graph<int>();
		}
		if (!tempInstances.ContainsKey((roomTypeIdA, instanceNumberA)))
		{
			addNode(roomTypeIdA, instanceNumberA);
		}
		if (!tempInstances.ContainsKey((roomTypeIdB, instanceNumberB)))
		{
			addNode(roomTypeIdB, instanceNumberB);
		}
		var instanceIdA = tempInstances[(roomTypeIdA, instanceNumberA)];
		var instanceIdB = tempInstances[(roomTypeIdB, instanceNumberB)];

		roomInstancesConnections.addConnection(instanceIdA, instanceIdB);
	}

}
public class Map
{
	
	public Dictionary<Vector2I, Tile> tiles = [];
	public Dictionary<int, Room> rooms = [];
	public Dictionary<int, RoomType> roomTypes = [];

	private int currenRoomTypeid = 0;
	public int addRoomType(RoomType roomType)
	{
		var id = currenRoomTypeid;
		roomTypes[id] = roomType;
		roomType.id = id;
		currenRoomTypeid += 1;
		return id;
	}

	public int addCompoundRoomType(RoomPlacementPartialSolution sol)
	{
		var id = currenRoomTypeid;
		var enclosingRect = sol.rooms.First().getRect();
		foreach (var room in sol.rooms)
		{
			enclosingRect = enclosingRect.Merge(room.getRect());
		}

		var compoundRoomPlacement = new CompoundRoomPlacement();

		foreach (var room in sol.rooms)
		{
			compoundRoomPlacement.rooms.Add(room with {centerOfRotation = room.centerOfRotation - enclosingRect.Position});
		}
		foreach (var connection in sol.connections)
		{
			compoundRoomPlacement.connections.Add(connection);
		}

		var roomType = new RoomType
		{
			size = enclosingRect.Size,
			isVariableSize = false,
			isCompound = true,
			compoundRoomPlacement = compoundRoomPlacement,
			debugChar = "_"
		};
		foreach (var side in MathUtils.Definitions.FourDirections)
		{
			roomType.setConstraintForSide(side, DoorSideConstraint.Type.CantPlace);
			var intervals = new List<(int, int)>();
			foreach (var room in compoundRoomPlacement.rooms)
			{
				if (!room.roomType.isEntrance)
				{
					continue;
				}

				foreach (var localSide in MathUtils.Definitions.FourDirections)
				{
					if (room.roomType.doorSideConstraints[localSide].type == DoorSideConstraint.Type.ReservedForEntrance)
					{
						var globalSide = Functions.vec2ILocToGlobal(localSide, room.rotationId, Vector2I.Zero);
						if (globalSide == side)
						{
							var roomRect = room.getRect();
							var coordinates = enumerateSide(roomRect.Position, roomRect.Size, globalSide)
								.Skip(1)
								.SkipLast(1)
								.Select((pos) => Math.Abs(pos.X * globalSide.Y + pos.Y * globalSide.X)).ToList();
							
							intervals.Add((coordinates.Min(), coordinates.Max()));
						}
						break;
					}
				}
			}
			if (intervals.Count > 0)
			{
				roomType.setIntervalsConstraint(side, intervals);
			}

		}


		roomTypes[id] = roomType;
		roomType.id = id;
		currenRoomTypeid += 1;
		return id;
	}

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

	public bool canPlaceRoom(Vector2I tl, Vector2I size, int nextTo)
	{
		foreach (var pos in Functions.enumerateSize(tl, size))
		{
			var tile = getTile(pos);
			if (tile.type == Tile.Type.Wall)
			{
				if (Functions.isOnBorder(pos - tl, size))
				{
					continue;
				}
			}
			if (tile.type != Tile.Type.Free && tile.roomId != nextTo)
			{
				return false;
			}
		}
		return true;
	}
	public static IEnumerable<Vector2I> enumerateSide(Vector2I tl, Vector2I size, Vector2I side)
	{
		return enumerateSideForRoomPlacement(tl, size, Vector2I.One, side);
	}

	public static IEnumerable<Vector2I> enumerateSideForRoomPlacement(Vector2I tl, Vector2I size, Vector2I offsetSize, Vector2I side)
	{
		if (side == Vector2I.Right)
		{
			foreach (var y in GenericUtils.ListUtils.Interval(-(offsetSize.Y - 1), size.Y-1))
			{
				yield return tl + new Vector2I(size.X-1, y);
			}
			yield break;
		}
		else if (side == Vector2I.Down)
		{
			foreach (var x in GenericUtils.ListUtils.Interval(-(offsetSize.X-1), size.X-1))
			{
				yield return tl + new Vector2I(x, size.Y-1);
			}
			yield break;
		}
		else if (side == Vector2I.Left)
		{
			foreach (var y in GenericUtils.ListUtils.Interval(-(offsetSize.Y-1), size.Y-1))
			{
				yield return tl + new Vector2I(0, y) - new Vector2I(offsetSize.X-1, 0);
			}
			yield break;
		}
		else if (side == Vector2I.Up)
		{
			foreach (var x in GenericUtils.ListUtils.Interval(-(offsetSize.X-1), size.X-1))
			{
				yield return tl + new Vector2I(x, 0) - new Vector2I(0, offsetSize.Y-1);
			}
			yield break;
		}
	}

	public Vector2I? findPosToPlaceRoomOnSide(int startingRoom, Vector2I side, Vector2I size)
	{
		var room = rooms[startingRoom];
		foreach (var pos in enumerateSideForRoomPlacement(room.rect.Position, room.rect.Size, size, side))
		{
			if (canPlaceRoom(pos, size, startingRoom))
			{
				foreach (var border in Functions.getBorders(pos, size))
				{
					if (getNeigh(border).Any((x) => x.type == Tile.Type.Ground && x.roomId == startingRoom) 
					&& !Functions.isOnCorner(border, pos, size))
					{		
						return pos;
					}
				}
			}
		}
		return null;
	}

	public void generateFromRoomTypes(Vector2I tl, Random random, int startingRoomType, 
		Dictionary<int, int> roomTypeCount, Graph<int> roomConnections)
	{
		var currentCount = roomTypeCount.ToDictionary((x) => x.Key, (x) => x.Value );

		var startingRoom = addRoomRect(tl, roomTypes[startingRoomType].size, false, -1, -1, null, startingRoomType);
		currentCount[startingRoomType] -= 1;

		var roomsToExpand = new Queue<int>();
		roomsToExpand.Enqueue(startingRoom);
		GD.Print(getRepr());
		var sides = new List<Vector2I>(MathUtils.Definitions.FourDirections);
		while (roomsToExpand.Count > 0)
		{
			var roomid = roomsToExpand.Dequeue();
			var room = rooms[roomid];
			var roomTypeId = rooms[roomid].roomTypeId;
 
			foreach (var neighType in roomConnections.getNeighBours(roomTypeId))
			{
				if (currentCount[neighType] <= 0)
				{
					continue;
				}
				var neighRoomType = roomTypes[neighType];
				GenericUtils.ListUtils.Shuffle(random, sides);
				foreach (var side in sides)
				{
					var rotateSize = random.NextDouble() > 0.5;
					var finalSize = rotateSize ? new Vector2I(neighRoomType.size.Y, neighRoomType.size.X) : neighRoomType.size;
					if (currentCount[neighType] <= 0)
					{
						continue;
					}
					var pos = findPosToPlaceRoomOnSide(roomid, side, finalSize);
					if (pos != null)
					{
						
						var neighRoom = addRoomRect(pos.Value, finalSize, false, -1,  -1, null, neighType);
						currentCount[neighType] -= 1;
						addDoor(neighRoom, roomid);
						roomsToExpand.Enqueue(neighRoom);
						//break;
					}
				}
			
			}
			GD.Print(getRepr());

		}


	}


	public bool checkIfSatisfied(RoomPlacementProblem problem, RoomPlacementPartialSolution sol)
	{

		foreach (var node in problem.roomInstancesConnections.getNodes())
		{
			foreach (var neigh in problem.roomInstancesConnections.getNeighBours(node))
			{
				if (!sol.areConnected(node, neigh))
				{
					return false;
				}
			}
		}
		return true;
	}

	public IEnumerable<RoomPlacement> enumerateInitialRoomPlacement(Random random, RoomInstance instance)
	{
		var possibleRotationsIds = Enumerable.Range(0, 4).ToList();
		GenericUtils.ListUtils.Shuffle(random, possibleRotationsIds);
		var roomType = roomTypes[instance.roomTypeId];
		var minSize = roomType.isVariableSize ? roomType.minSize : roomType.size;
		var maxSize = roomType.isVariableSize ? roomType.maxSize : roomType.size;
		foreach (var finalSize in enumerateSizes(minSize, maxSize))
		{	
			var roomPlacement = new RoomPlacement
			{
				instanceId = instance.id,
				centerOfRotation = Vector2I.Zero,
				rotationId = possibleRotationsIds[0],
				roomType = roomTypes[instance.roomTypeId],
				finalSize = finalSize
			};
			yield return roomPlacement;
		}
		
	}

	public IEnumerable<Connection> enumerateRandomDoorPlacement(RoomPlacement from, RoomPlacement to, Vector2I side)
	{
		var fromRect = from.getRect();
		var toRect = to.getRect();

		foreach (var pos in enumerateSide(fromRect.Position, fromRect.Size, side))
		{
			if (!toRect.HasPoint(pos))
			{
				continue;
			}

			if (Functions.isOnCorner(pos, fromRect.Position, fromRect.Size))
			{
				continue;
			}

			if (Functions.isOnCorner(pos, toRect.Position, toRect.Size))
			{
				continue;
			}

			if (!from.canPlaceDoorOnSide(side, pos))
			{
				continue;
			}

			if (!to.canPlaceDoorOnSide(-side, pos))
			{
				continue;
			}

			var relPosInFromRoom = Functions.vec2IGlobalToLoc(pos, from.rotationId, from.centerOfRotation); 
			yield return new Connection
			{
				fromRoomId = from.instanceId,
				toRoomId = to.instanceId,
				relPosInFromRoom = relPosInFromRoom 
			};
			
		}
	}

	public IEnumerable<Vector2I> enumerateSizes(Vector2I from, Vector2I to)
	{
		Debug.Assert(from.X <= to.X);
		Debug.Assert(from.Y <= to.Y);
		if (from == to)
		{
			yield return from;
			yield break;
		}

		var maxOffX = to.X - from.X;
		var maxOffY = to.Y - from.Y;
		foreach (var offX in Enumerable.Range(0, maxOffX+1))
		{
			foreach (var offY in Enumerable.Range(0, maxOffY+1))
			{
				yield return new Vector2I(from.X + offX, from.Y + offY);
			}
		}
	}

	public float rankExpansionSideByCurrentSol(RoomPlacementPartialSolution sol, RoomPlacement from, RoomInstance to, Vector2I side)
	{
		var currentScore = 0f;
		foreach (var room in sol.rooms)
		{
			var directionToRoom = ((Vector2)from.getTl()).DirectionTo(room.getTl());
			currentScore += directionToRoom.Dot(side);
		}
		return currentScore;
	}

	public IEnumerable<(RoomPlacement, Connection)> enumerateRandomRoomPlacements(Random random, RoomPlacementPartialSolution sol, RoomPlacement from, RoomInstance to)
	{
		var possibleRotations = Enumerable.Range(0, 4).ToList();
		GenericUtils.ListUtils.Shuffle(random, possibleRotations);
		var possibleSides = new List<Vector2I>(MathUtils.Definitions.FourDirections).OrderByDescending((x) =>
		{
			return rankExpansionSideByCurrentSol(sol, from, to, x);
		}).ToList();

		GenericUtils.ListUtils.Shuffle(random, possibleSides);

		var roomTypeTo = roomTypes[to.roomTypeId];

		var fromRect = from.getRect();
		foreach (var side in possibleSides)
		{
			foreach (var rotation in possibleRotations)
			{
				var minSize = roomTypeTo.isVariableSize ? roomTypeTo.minSize : roomTypeTo.size;
				var maxSize = roomTypeTo.isVariableSize ? roomTypeTo.maxSize : roomTypeTo.size;
				foreach (var finalSize in enumerateSizes(minSize, maxSize))
				{
					
					var offsetSize = rotation % 2 == 0 ? finalSize : new Vector2I(finalSize.Y, finalSize.X); 
					foreach (var pos in enumerateSideForRoomPlacement(fromRect.Position, fromRect.Size, offsetSize, side))
					{
						//if pos is tl and we are rotated where is the center of rotation
						var toPlacement = new RoomPlacement
						{
							instanceId = to.id,
							centerOfRotation = Vector2I.Zero, 
							rotationId = rotation,
							roomType = roomTypes[to.roomTypeId],
							finalSize = finalSize
						};
						var amountToTranslate = pos - toPlacement.getTl();
						toPlacement.translate(amountToTranslate);
						if (!sol.intersects(toPlacement) && !sol.intersectsWithEntrancesBoundaries(toPlacement))
						{
							foreach (var doorPlacement in enumerateRandomDoorPlacement(from, toPlacement, side))
							{
								
								yield return (toPlacement, doorPlacement);
							}
						}

					}
				}
			} 
		}
	}

	public float rankRoom(RoomType roomType)
	{
		if (roomType.isEntrance)
		{
			return float.PositiveInfinity;
		}
		if (!roomType.isVariableSize)
		{
			return roomType.size.X * roomType.size.Y;
		}
		return roomType.minSize.X * roomType.minSize.Y;
	}

	public async Task<RoomPlacementPartialSolution> solveConstraintProblem(Random random, RoomPlacementProblem problem)
	{
		foreach(var instance in problem.roomInstances.OrderByDescending((x) => rankRoom(roomTypes[x.roomTypeId])))
		{
			foreach (var initialRoomPlacement in enumerateInitialRoomPlacement(random, instance))
			{
				var sol = RoomPlacementPartialSolution.fromRoomPlacement(initialRoomPlacement);
				var newSol = await solveConstraintProblem(random, problem, sol, instance.id);
				if (newSol == null)
				{
					continue;
				}
				return newSol;
			}
		}
		return null;
	}

	public int? findInstanceToExpandInSolution(RoomPlacementProblem problem, RoomPlacementPartialSolution sol)
	{
		foreach (var room in sol.rooms)
		{
			foreach (var neighId in problem.roomInstancesConnections.getNeighBours(room.instanceId))
			{
				if (!sol.areConnected(room.instanceId, neighId))
				{
					return room.instanceId;
				}
			}
		}
		return null;
	}

	public Connection? getConnectionBetweenTwoRoomPlacement(RoomPlacement from, RoomPlacement to)
	{
		var side = Vector2I.Zero;
		var rectFrom = from.getRect();
		var rectTo = to.getRect();
		if (rectTo.Position.X == rectFrom.End.X-1)
		{
			side = Vector2I.Right;
		}
		else if (rectFrom.Position.X == rectTo.End.X-1)
		{
			side = Vector2I.Left;
		}

		else if (rectTo.Position.Y == rectFrom.End.Y-1)
		{
			side = Vector2I.Down;
		}
		else if (rectFrom.Position.Y == rectTo.End.Y-1)
		{
			side = Vector2I.Up;
		}

		foreach (var connection in enumerateRandomDoorPlacement(from, to, side))
		{
			return connection;
		}
		return null;
	}

	public RoomPlacementPartialSolution currentSol;
	public float delaybetweenUpdates = 0.0001f;
	public int currentStep = 0;

	public async Task<RoomPlacementPartialSolution> solveConstraintProblem(Random random, RoomPlacementProblem problem, RoomPlacementPartialSolution sol, int roomInstanceToExpand)
	{
		currentStep += 1;
		currentSol = sol;
	
		await Task.Delay(TimeSpan.FromSeconds(delaybetweenUpdates));

		if (checkIfSatisfied(problem, sol))
		{
			return sol;
		}

		var roomInstancePlacement = sol.rooms.First((x) => x.instanceId == roomInstanceToExpand);
		var neighboursToPlace = problem.roomInstancesConnections.getNeighBours(roomInstanceToExpand)
			.Where((neigh) => !sol.areConnected(roomInstanceToExpand, neigh))
			.OrderByDescending ((neigh) =>
			{
				var roomType = roomTypes[problem.roomInstances.First((x) => x.id == neigh).roomTypeId];	
				return rankRoom(roomType);
			});

		foreach (var instanceNeigh in neighboursToPlace)
		{
			var alreadyPlacedRoom = sol.rooms.Select((x) => (RoomPlacement?)x).FirstOrDefault((x) => x.Value.instanceId == instanceNeigh); 
			if (alreadyPlacedRoom != null)
			{
				if (!alreadyPlacedRoom.Value.getRect().Intersects(roomInstancePlacement.getRect()))
				{
					return null;
				}
				var connection = getConnectionBetweenTwoRoomPlacement(roomInstancePlacement, alreadyPlacedRoom.Value);
				if (connection == null)
				{
					return null;
				}
				sol.connections.Add(connection.Value);
				continue;
			}

			foreach (var (roomPlacement, connection) in enumerateRandomRoomPlacements(random, sol, 
				roomInstancePlacement, 
				problem.roomInstances.First((x) => x.id == instanceNeigh))
				)
			{
				
				var expandedSol = sol.expandSolution(roomPlacement, connection);
				var newSol = await solveConstraintProblem(random, problem, expandedSol, instanceNeigh);
				if (newSol == null)
				{
					continue;
				}
				return newSol;
			}
			return null;

		}
		var nextNodeToExpand = findInstanceToExpandInSolution(problem, sol);
		if (nextNodeToExpand != null)
		{
			return await solveConstraintProblem(random, problem, sol, nextNodeToExpand.Value);
		}
		return sol;

	} 

	public int addRotations(int from, int to)
	{
		return Mathf.Wrap(from + to, 0, 4);
	}

	public void drawPlacement(RoomPlacement placement, int parentRotationId, Vector2I parentCenterOfRotation, List<Connection> connectionsToPlace)
	{
		var ownGlobalRotation = addRotations(parentRotationId, placement.rotationId);

		var ownGlobalCoR = Functions.vec2ILocToGlobal(placement.centerOfRotation, parentRotationId, parentCenterOfRotation);

		if (placement.roomType.isCompound)
		{
			GD.Print($"placement {placement.roomType.debugChar} with rotation {ownGlobalRotation} cor {ownGlobalCoR}");
			var temp = new RoomPlacement
			{
				centerOfRotation = ownGlobalCoR,
				rotationId = ownGlobalRotation,
				finalSize = placement.roomType.size
			};
			var tl = temp.getRect().Position;
			var size = temp.getRect().Size;
			GD.Print($"   tl {tl} size {size}");
			addRoomRect(tl, size, false, -1, -1, null, placement.roomType.id);

			foreach (var room in placement.roomType.compoundRoomPlacement.rooms)
			{
				var connections = placement.roomType.compoundRoomPlacement.connections.Where((x) => x.fromRoomId == room.instanceId);
				drawPlacement(room, ownGlobalRotation, ownGlobalCoR, connections.ToList());
			}
			placeDoorsInRefFrame(connectionsToPlace.ToList(), ownGlobalRotation, ownGlobalCoR);
			return;
		}

		var shiftedPlacement = placement with
		{
			rotationId = ownGlobalRotation,
			centerOfRotation = ownGlobalCoR
		};

		GD.Print($"placement {placement.roomType.debugChar} with rotation {shiftedPlacement.rotationId} cor {shiftedPlacement.centerOfRotation}");
		GD.Print($"   local rot {placement.rotationId} local cor {placement.centerOfRotation}");
		GD.Print($"   tl {shiftedPlacement.getRect().Position} size {shiftedPlacement.getRect().Size}");

		addRoomRect(shiftedPlacement.getRect().Position, shiftedPlacement.getRect().Size, false, -1, -1, null, placement.roomType.id);
		placeDoorsInRefFrame(connectionsToPlace, ownGlobalRotation, ownGlobalCoR);

	}

	private void placeDoorsInRefFrame(IEnumerable<Connection> connectionsToPlace, int rotation, Vector2I origin)
	{
		foreach (var connection in connectionsToPlace)
		{
			var pos = Functions.vec2ILocToGlobal(connection.relPosInFromRoom, rotation, origin);
			setTile(pos, getTile(pos) with { type = Tile.Type.Door });
			GD.Print($"Door: {pos}");
		}
	}


	public void addSolution(RoomPlacementPartialSolution solution)
	{
		foreach (var placement in solution.rooms)
		{
			drawPlacement(placement, 0, Vector2I.Zero, solution.connections.Where((x) => x.fromRoomId == placement.instanceId).ToList());
		}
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

	public String getRepr(bool showRoomId = false, bool showRoomType = false)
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
						if (showRoomType && tile.roomId != -1)
						{
							s += roomTypes[rooms[tile.roomId].roomTypeId].debugChar;	
							break;
						} 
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
	public int addRoomRect(Vector2I tl, Vector2I size, bool keep=false, int mergeWith=-1, int relativeToRoom=-1, Vector2I? relVec=null, int roomTypeId=-1)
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
			rooms[currRoomId] = new Room {rect = new Rect2I(tl, size), roomTypeId=roomTypeId};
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
				if (getTile(pos).type == Tile.Type.Door)
				{
					continue;
				}
				setTile(pos, new Tile{type = Tile.Type.Ground, roomId = id});
			}
		}

		foreach(var border in Functions.getBorders(size))
		{
			var pos = tl + border;
			if (getTile(pos).type == Tile.Type.Door)
			{
				continue;
			}
			setTile(pos, getTile(pos) with {type = Tile.Type.Wall, roomId = id});
		}

		if(mergeWith != -1)
		{
			var wallsToRemove = new List<Vector2I>();
			foreach(var border in Functions.getBorders(size))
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
		return Functions.getNeighbours4(pos).Select((x) => getTile(x));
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
		foreach (var tileFrom in Functions.getBorders(roomFrom.rect.Position, roomFrom.rect.Size))
		{
			if (getTile(tileFrom).roomId != from)
			{
				continue;
			}
			if (getNeigh(tileFrom).Count((x) => x.roomId != from) > 1)
			{
				continue;
			}
			foreach (var tileTo in Functions.getBorders(roomTo.rect.Position, roomTo.rect.Size))
			{
				if (getTile(tileTo).roomId != to)
				{
					continue;
				}
				if (getNeigh(tileTo).Count((x) => x.roomId != to) > 1)
				{
					continue;
				}
				var distance = Functions.manhattanDistance(tileFrom, tileTo);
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
			(x) => Functions.getNeighbours4(x).Where((x) => 
			{
				var t = getTile(x);
				return t.type == Tile.Type.Free || t.type == Tile.Type.Ground;
			}),
			EqualityComparer<Vector2I>.Default,
			(a, b) => Functions.manhattanDistance(a, b),
			(a, b) => Functions.manhattanDistance(a, b),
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
			foreach (var neigh in Functions.getNeighbours8(tile))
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

		foreach (var circlePoint in GenericUtils.GridShapes.circle(radius))
		{
			var pos = center + circlePoint;
			setTile(pos, getTile(pos) with {type = Tile.Type.Wall, roomId = id});
		}

		var floodFilledPoints = GenericUtils.GraphSearchUtils.FloodFill(center, (x) => Functions.getNeighbours4(x)
			.Where((n) => getTile(n).type != Tile.Type.Wall));
		
		floodFilledPoints.ForEach((x) => setTile(x, new Tile{type = Tile.Type.Ground, roomId=id}));

		return id;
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