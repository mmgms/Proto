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
	public int objId = -1;

	public Tile()
	{
	}
}

public struct DoorSideConstraint
{
	public enum Type {None, CantPlace, OnlyOnCenter, Interval, ReservedForEntrance, Entrances}
	public Type type;
	public int intervalA;
	public int intervalB;
	public List<(int, int)> intervals;
	public List<int> entranceRoomInstanceId;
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

	public bool isHostile;
	public bool isTrespassing;

	public bool isObject;
	public bool isOutside;
	public List<CharacterScene.DisguiseType> allowedDisguises = [];

	public String roomThemeName;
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

	public RoomType setIntervalsConstraint(Vector2I side, List<(int, int)> intervals, List<int> instanceIds)
	{
		doorSideConstraints[side] = new DoorSideConstraint{type= DoorSideConstraint.Type.Entrances, intervals=intervals, entranceRoomInstanceId= instanceIds};
		return this;
		
	}
}


public struct RoomPlacement
{
	public int instanceId;
	public int uniqueId;
	public int parentId;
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
		if(constraintType == DoorSideConstraint.Type.Entrances)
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
	public bool connectsWithParent;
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
	public struct Door
	{
		public int from; 
		public int to; 
		public Vector2I position;
	}
	public List<Door> doors = [];
	public Dictionary<Vector2I, Tile> tiles = [];
	public Dictionary<int, RoomPlacement> rooms = [];
	public Dictionary<int, RoomType> roomTypes = [];

	public IEnumerable<int> iterateRoomsLeafToRootBiggerFirst()
	{
		var parentIds = rooms.Values.Where((x) => x.parentId == -1).Select((x) => x.uniqueId);
		Func<int, float> roomSorter = (id) =>
		{
			return rooms[id].getRect().Area;
		};
		foreach (var parentId in parentIds)
		{
			foreach (var id in iterateParentRoom(parentId, roomSorter))
			{
				yield return id;
			}
		}
	}

	public IEnumerable<int> iterateParentRoom(int id, Func<int, float> roomSorter)
	{
		foreach (var childId in getChildrenOfRoom(id, roomSorter))
		{
			foreach (var resId in iterateParentRoom(childId, roomSorter))
			{
				yield return resId;
			}
		}
		yield return id;
	}

	public IEnumerable<int> getChildrenOfRoom(int id, Func<int, float> roomSorter)
	{
		return rooms.Values.Where((x) => x.parentId == id).Select((x) => x.uniqueId).OrderByDescending((id) => roomSorter(id));
	}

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
			var instanceIds = new List<int>();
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
							instanceIds.Add(room.instanceId);
						}
						break;
					}
				}
			}
			if (intervals.Count > 0)
			{
				roomType.setIntervalsConstraint(side, intervals, instanceIds);
			}

		}


		roomTypes[id] = roomType;
		roomType.id = id;
		currenRoomTypeid += 1;
		return id;
	}


	public int addCompoundRoomType(List<RoomPlacement> rooms, int offset)
	{

		var enclosingRect = rooms[0].getRect();
		foreach (var room in rooms)
		{
			enclosingRect = enclosingRect.Merge(room.getRect());
		}
		enclosingRect = enclosingRect.Grow(offset);

		var compoundRoomPlacement = new CompoundRoomPlacement
		{
			rooms = rooms.Select((x) => x with {centerOfRotation = x.centerOfRotation + Vector2I.One * offset}).ToList()
		};

		foreach (var room in rooms)
		{
			foreach (var side in MathUtils.Definitions.FourDirections)
			{
				
				foreach (var connection in enumerateRandomDoorPlacement(room, null, side))
				{
					compoundRoomPlacement.connections.Add(connection);
					break;
				}
			}
		}

		var roomType = new RoomType
		{
			size = enclosingRect.Size,
			isCompound = true,
			compoundRoomPlacement = compoundRoomPlacement
		};

		var id = currenRoomTypeid;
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

	public RoomPlacement? getRoomPlacement(int id)
	{
		if (!rooms.TryGetValue(id, out RoomPlacement value))
		{
			return null;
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

	public IEnumerable<Connection> enumerateRandomDoorPlacement(RoomPlacement from, RoomPlacement? to, Vector2I side)
	{
		var fromRect = from.getRect();
		var toRect = new Rect2I();
		if (to.HasValue)
		{
			toRect = to.Value.getRect();
		}


		foreach (var pos in enumerateSide(fromRect.Position, fromRect.Size, side))
		{
			if (to.HasValue)
			{
				if (!toRect.HasPoint(pos))
				{
					continue;
				}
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

			if (to.HasValue)
			{
				
				if (!to.Value.canPlaceDoorOnSide(-side, pos))
				{
					continue;
				}
			}

			var relPosInFromRoom = Functions.vec2IGlobalToLoc(pos, from.rotationId, from.centerOfRotation); 
			yield return new Connection
			{
				fromRoomId = from.instanceId,
				toRoomId = to.HasValue ? to.Value.instanceId : -1,
				connectsWithParent = !to.HasValue,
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

	public void buildDoorList()
	{
		foreach (var pos in doorPositions)
		{
			var roomIds = getDoorConnectedRooms(pos).ToList();
			if (roomIds.Count < 2)
			{
				continue;
			}
			var roomIdFrom = roomIds[0]; 
			var roomIdTo = roomIds[1]; 
			if (rooms[roomIdFrom].parentId == rooms[roomIdTo].parentId)
			{
				GD.Print($"{rooms[roomIdFrom].roomType.name} -> {rooms[roomIdTo].roomType.name} at {pos}");
				doors.Add(new Door
				{
					position = pos,
					from = roomIdFrom,
					to = roomIdTo
				});
				continue;
			}
			foreach (var parentFrom in iterateRoomChildToParent(roomIdFrom))
			{
				foreach (var parentTo in iterateRoomChildToParent(roomIdTo))
				{
					if (parentFrom.uniqueId == parentTo.uniqueId)
					{
						continue;
					}
					GD.Print($"{parentFrom.roomType.name} -> {parentTo.roomType.name} at {pos}");
					doors.Add(new Door
					{
						position = pos,
						from = parentFrom.uniqueId,
						to = parentTo.uniqueId
					});
				}
			}
		}
	}

	// public void buildDoorList(int parentId)
	// {
	// 	var room = rooms[parentId];
	// 	foreach (var child in getChildrenOfRoom(parentId, (x) => 0))
	// 	{
	// 		var roomChild = rooms[child];
	// 		foreach (var connection in room.roomType.compoundRoomPlacement.connections)
	// 		{
	// 			if (connection.fromRoomId == roomChild.instanceId)
	// 			{
	// 				var toUniqueId = -1;
	// 				if (!connection.connectsWithParent)
	// 				{
	// 					toUniqueId = getChildrenOfRoom(parentId, (x) => 0).First((x) => rooms[x].instanceId == connection.toRoomId);
	// 				}
	// 				var globalPlacement = getRoomGlobalPlacement(roomChild.uniqueId);
	// 				var doorGlobalPos = Functions.vec2ILocToGlobal(connection.relPosInFromRoom, globalPlacement.rotationId, globalPlacement.centerOfRotation); 
	// 				doors.Add(new Door
	// 				{
	// 					from = roomChild.uniqueId,
	// 					to = connection.connectsWithParent ? parentId : toUniqueId,
	// 					position = doorGlobalPos
	// 				});
	// 			}				
	// 		}
	// 		buildDoorList(roomChild.uniqueId);
	// 	}
	// }

	public void addRoomPlacement(RoomPlacement placement)
	{
		addRoomPlacement(placement, 0, Vector2I.Zero,[], -1);
	}

	public int addRoomPlacement(RoomPlacement placement, int parentRotationId, Vector2I parentCenterOfRotation, List<Connection> connectionsToPlace, int parentId, 
		bool setTiles=true)
	{
		var uniqueId = currRoomId;
		currRoomId += 1;
		rooms[uniqueId] = placement with {uniqueId = uniqueId, parentId = parentId};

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
			if (setTiles)
			{
				setTilesInRect(tl, size, uniqueId);
				placeDoorsInRefFrame(connectionsToPlace, ownGlobalRotation, ownGlobalCoR);
			}

			foreach (var room in placement.roomType.compoundRoomPlacement.rooms)
			{
				var connections = placement.roomType.compoundRoomPlacement.connections.Where((x) => x.fromRoomId == room.instanceId).ToList();
				addRoomPlacement(room, ownGlobalRotation, ownGlobalCoR, connections, uniqueId);
			}
			return uniqueId;
		}

		var shiftedPlacement = placement with
		{
			rotationId = ownGlobalRotation,
			centerOfRotation = ownGlobalCoR
		};

		GD.Print($"placement {placement.roomType.debugChar} with rotation {shiftedPlacement.rotationId} cor {shiftedPlacement.centerOfRotation}");
		GD.Print($"   local rot {placement.rotationId} local cor {placement.centerOfRotation}");
		GD.Print($"   tl {shiftedPlacement.getRect().Position} size {shiftedPlacement.getRect().Size}");

		if (setTiles)
		{
			setTilesInRect(shiftedPlacement.getRect().Position, shiftedPlacement.getRect().Size, uniqueId);
			placeDoorsInRefFrame(connectionsToPlace, ownGlobalRotation, ownGlobalCoR);
		}
		return uniqueId;

	}

	public int addObject(int id, Vector2I size, Vector2I topLeft, int rotationid, int relativeToRoom)
	{
		var room = rooms[relativeToRoom];
		var global = getRoomGlobalPlacement(relativeToRoom);
		addRoomPlacement(new RoomPlacement {finalSize = size, centerOfRotation = topLeft, rotationId = rotationid, roomType = new RoomType{id = -1, isObject=true}}, 
			global.rotationId, global.centerOfRotation, [], relativeToRoom, false);
		var globalRect = getRoomGlobalPlacement(currRoomId-1).getRect();
		foreach (var pos in Functions.enumerateSize(globalRect.Position, globalRect.Size))
		{
			setTile(pos, getTile(pos) with {objId = id});
		}
		return currRoomId - 1;
	}

	public IEnumerable<Vector2I> iterateUnoccupiedPositionInRoom(int roomId)
	{
		var rect = getRoomGlobalPlacement(roomId).getInsideRect();
		foreach (var pos in Functions.enumerateSize(rect.Position, rect.Size))
		{
			var tile = getTile(pos);
			if (tile.objId == -1)
			{
				yield return pos;
			}
			
		}
	}

	private List<Vector2I> doorPositions = [];

	private void placeDoorsInRefFrame(IEnumerable<Connection> connectionsToPlace, int rotation, Vector2I origin)
	{
		foreach (var connection in connectionsToPlace)
		{
			var pos = Functions.vec2ILocToGlobal(connection.relPosInFromRoom, rotation, origin);
			setTile(pos, getTile(pos) with { type = Tile.Type.Door });
			doorPositions.Add(pos);
 			GD.Print($"Door: {pos}");
		}
	}


	public void addSolution(RoomPlacementPartialSolution solution)
	{
		foreach (var placement in solution.rooms)
		{
			addRoomPlacement(placement, 0, Vector2I.Zero, 
				solution.connections.Where((x) => x.fromRoomId == placement.instanceId).ToList(),
				-1);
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



	public IEnumerable<(Vector2I, int)> getConnectedDoorsForRoom(int id)
	{
		var room = rooms[id];
		var globalRect = getRoomGlobalPlacement(id).getRect();
		foreach (var border in Functions.getBorders(globalRect.Position, globalRect.Size))
		{
			if (getTile(border).type == Tile.Type.Door)
			{
				yield return (border, getDoorConnectedRooms(border).First((x) => x != id));
			}
		}
	}
	public Vector2I? getPositionInFrontOfDoor(int toRoomId, int intoRoomId)
	{
		var (doorTile, idx) = getConnectedDoorsForRoom(intoRoomId).First((x) => x.Item2 == toRoomId);
		return getPositionInFrontOfDoor(doorTile, intoRoomId);
	}

	public Vector2I? getPositionInFrontOfDoor(Vector2I doorTile, int intoRoomId)
	{
		foreach (var posInFrontOfDoor in Functions.getNeighbours4(doorTile))
		{
			var tile = getTile(posInFrontOfDoor);
			if (tile.type != Tile.Type.Ground)
			{
				continue;
			}
			if (tile.roomId != intoRoomId)
			{
				continue;
			}
			return posInFrontOfDoor;
		}
		return null;
	}
	public Vector2I? getPositionInFrontOfDoorIntoRoomType(Vector2I doorTile, int roomType)
	{
		foreach (var posInFrontOfDoor in Functions.getNeighbours4(doorTile))
		{
			var tile = getTile(posInFrontOfDoor);
			if (tile.type != Tile.Type.Ground)
			{
				continue;
			}
			if (rooms[tile.roomId].roomType.id != roomType)
			{
				continue;
			}
			return posInFrontOfDoor;
		}
		return null;
	}

	public (int, Vector2I) getGlobalTransformFromLocalInRoomId(int rotationId, Vector2I localPos, int roomid)
	{
		var globalPlacement = getRoomGlobalPlacement(roomid);
		
		return (addRotations(rotationId, globalPlacement.rotationId), 
			Functions.vec2ILocToGlobal(localPos, globalPlacement.rotationId, globalPlacement.centerOfRotation));
	}

	public IEnumerable<Vector2I> findDoorPositionsByRoomTypes(int roomTypeFrom, int roomTypeTo)
	{
		foreach (var door in doors)
		{
			var roomFrom = rooms[door.from];
			var roomTo = rooms[door.to];

			if ((roomFrom.roomType.id == roomTypeFrom && roomTo.roomType.id == roomTypeTo)
				|| (roomTo.roomType.id == roomTypeFrom && roomFrom.roomType.id == roomTypeTo))
			{
				yield return door.position;
			}
		}
	}

	public IEnumerable<int> getDoorConnectedRooms(Vector2I pos)
	{
		return Functions.getNeighbours4(pos)
			.Select((x) => getTile(x))
			.Where((x) => x.type == Tile.Type.Ground)
			.Select((x) => x.roomId);
	}

	public int getDoorRotationId(Vector2I pos)
	{
		var neighs = Functions.getNeighbours4(pos).Where((p) => getTile(p).type == Tile.Type.Ground).Take(2).ToList();
		var diff = (neighs[0] - neighs[1]);
		if (diff.X > 0)
		{
			return 0;
		}
		if (diff.X < 0)
		{
			return 2;
		}
		if (diff.Y > 0)
		{
			return 1;
		}
		if (diff.Y < 0)
		{
			return 3;
		}
		return 0;
	}

	public int? findRoomPlacementByRoomTypeId(int id)
	{
		foreach (var (roomId, room) in rooms)
		{
			if (room.roomType.id == id)
			{
				return roomId;
			}
		}
		return null;
	}

	public IEnumerable<int> iterateAllRoomsOfType(int id)
	{
		foreach (var (roomId, room) in rooms)
		{
			if (room.roomType.id == id)
			{
				yield return roomId;
			}
		}
	}

	public bool isRoomTrespassing(int childId, CharacterScene.DisguiseType disguiseType)
	{
		return iterateRoomChildToParent(childId)
			.Any((x) => x.roomType.isTrespassing && !x.roomType.allowedDisguises.Contains(disguiseType));
	}

	public bool isRoomHostile(int childId, CharacterScene.DisguiseType disguiseType)
	{
		return iterateRoomChildToParent(childId)
			.Any((x) => x.roomType.isHostile && !x.roomType.allowedDisguises.Contains(disguiseType));
	}

	public IEnumerable<RoomPlacement> iterateRoomChildToParent(int uniqueid)
	{
		var currentId = uniqueid;
		while (true)
		{
			var room = rooms[currentId];
			yield return room;
			if (room.parentId == -1)
			{
				break;
			}
			currentId = room.parentId;
		}
	}

	public RoomPlacement getRoomGlobalPlacement(int uniqueid)
	{
		var room = rooms[uniqueid];
		var parentId = room.parentId;
		while (parentId != -1)
		{
			var parentRoom = rooms[parentId];
			room = room with {
				rotationId = addRotations(room.rotationId, parentRoom.rotationId),
				centerOfRotation = Functions.vec2ILocToGlobal(room.centerOfRotation, parentRoom.rotationId, parentRoom.centerOfRotation)};
			parentId = parentRoom.parentId;
		}
		return room;
	}

	public String getReprCustom(Func<Vector2I, String> getChar, bool includeSpace)
	{
		var s = "";
		var size = getSize();
		var tl = getTl();

		foreach (var y in Enumerable.Range(0, size.Y))
		{
			s += $"{y:0000}: ";
			foreach (var x in Enumerable.Range(0, size.X))
			{
				s += getChar(tl + new Vector2I(x, y));
				if (includeSpace)
				{
					s += " ";
				}
			}
			s += "\n";
		}
		return s;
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
				if (tile.objId != -1)
				{
					s += $"{tile.objId} ";
					continue;	
				}
				switch (tile.type)
				{
					case Tile.Type.Free:
						s += " ";
						break;
					case Tile.Type.Ground:
						if (showRoomType && tile.roomId != -1)
						{
							s += rooms[tile.roomId].roomType.debugChar;	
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
	public int setTilesInRect(Vector2I tl, Vector2I size, int id)
	{
		foreach (var x in Enumerable.Range(0, size.X))
		{
			foreach (var y in Enumerable.Range(0, size.Y))
			{
				var pos = tl + new Vector2I(x, y);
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

		return id;
	}

	public IEnumerable<Tile> getNeigh(Vector2I pos)
	{
		return Functions.getNeighbours4(pos).Select((x) => getTile(x));
	}
}