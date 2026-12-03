using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BT;
using Godot;
using HSM;
using MathUtils;

public class AiController
{
	public delegate void BodyWokenUp();
	public BodyWokenUp OnBodyWokenUp; 
	
	public delegate void RangedAggro(bool enabled);
	public RangedAggro OnRangedAggro; 


	public delegate void PercVisibleTargetChanged(int targetId, float perc);
	public PercVisibleTargetChanged OnPercVisibleTargetChanged; 


	public CharacterScene characterScene;

	public CompoundState modeHsm;

	private Event targetSpotted = new Event("TargetSpotted");
	private Event targetLost = new Event("TargetLost");

	private Event noiseHeard = new Event("NoiseHeard");

	private Event bodySeen = new Event("BodySeen");
	private Event bodyWokenUp = new Event("BodyWokenUp");
	private Event investigationOver = new Event("InvestigationOver");


	public AiVision3D aiVision;
	public float maxVisRange = 10;
	public float maxVisRangeClose = 1.5f;
	public float visionConeDeg = 60;

	public float speedIdle = 1f;
	public float speedInvestigate = 2.0f;
	public float speedAgggro = 2.0f;

	private Func<CharacterScene, CharacterScene, bool> isTarget;
	private Func<Vector3, Vector3, float, Vector3?> getTargetingPosition;
	private Func<Vector3, Vector3, IEnumerable<Vector3>> getPath;

	public struct TileDoorInfo
	{
		public bool isOpen;
	}

	private Func<Vector3I, bool> isTileWalkable;
	private Func<Vector3I, TileDoorInfo?> getTileDoorInfo;
	private Action<Vector3I> openDoor;
	private Func<Vector3I, Transform3D> findTransformForDoorPatrol;
	private Func<CharacterScene, bool> isNearTrespassingZone;
	private Func<CharacterScene, bool> isInTrespassingZone;


	private Func<Vector3, Vector3, bool> checkCanShoot;
	private CharacterScene currentTarget;

	private List<Vector3> currentPath;

	private int currentPathIdx = 0;
	private Vector3 lastTargetPosition;

	private float distanceToWaypointReached = 0.25f;
	private float distanceToReplan = 1f;
	private float distanceToAttackMelee = 1f;

	private float timeToDeaggro = 5f;


	private float timeTargetLost;

	private CompoundState rangedState;
	private IState investigateState;

	private IState meleeState;

	private IState followWallState;

	private IState followCharacterState;

	private bool lastIsTargetVisible;

	public enum AggroMode {Melee, Ranged}
	
	public enum IdleMode {PatrolPosition, FollowWall, PatrolDoor}

	public Transform3D patrolTransform;

	public CharacterScene alliedCharacter;

	public Event allyAddedEvent = new Event("AllyAddedEvent");

	public void setAlly(CharacterScene characterScene)
	{
		alliedCharacter = characterScene;
		modeHsm.handleEvent(allyAddedEvent);
	}

	public CharacterScene targetShootingAtMe;
	public Event hitByProjectileEvent = new Event("HitByProjectile");
	public void setTargetAfterHitByProjectile(CharacterScene characterScene)
	{
		targetShootingAtMe = characterScene; 
		modeHsm.handleEvent(hitByProjectileEvent);
	}

	private Vector3 spawnPosition;
	public AiController(CharacterScene characterScene, AggroMode mode, IdleMode idleMode, 
		Func<CharacterScene, CharacterScene, bool> isTarget, 
		Func<Vector3, Vector3, IEnumerable<Vector3>> getPath, 
		Func<Vector3, Vector3, float, Vector3?> getTargetingPosition,
		Func<Vector3, Vector3, bool> checkCanShoot,
		Func<Vector3I, bool> isTileWalkable,
		Func<Vector3I, TileDoorInfo?> getTileDoorInfo,
		Action<Vector3I> openDoor,
		Func<Vector3I, Transform3D> findTransformForDoorPatrol,
		Func<CharacterScene, bool> isNearTrespassingZone,
		Func<CharacterScene, bool> isInTrespassingZone
		)
	{
		currentPath = [];
		this.isTarget = isTarget;
		this.characterScene = characterScene;
		this.getPath = getPath;
		this.getTargetingPosition = getTargetingPosition;
		this.checkCanShoot = checkCanShoot;
		this.getTileDoorInfo = getTileDoorInfo;
		this.isTileWalkable = isTileWalkable;
		this.openDoor = openDoor;
		this.findTransformForDoorPatrol = findTransformForDoorPatrol;
		this.isNearTrespassingZone = isNearTrespassingZone;
		this.isInTrespassingZone = isInTrespassingZone;

		spawnPosition = characterScene.GlobalPosition;

		aiVision = new AiVision3D(characterScene.GetWorld3D(), Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer, () => characterScene.getHeadPositionModel());
		aiVision.AddShape(new AiVision3D.AiVision3DShapeCone(maxVisRange, visionConeDeg / 2).SetDirectionCallback(() => characterScene.getHeading()));
		//aiVision.AddShape(new AiVision3D.AiVision3DShapeSphere(maxVisRangeClose));
		aiVision.AddShape(new AiVision3D.AiVision3DShapeCone(maxVisRangeClose, 90).SetDirectionCallback(() => characterScene.getHeading()));
		aiVision.SetAreaGetEndRaycastPosition((hb) => (hb.GetParent() as CharacterScene).getDetectPosition());


		setupMeleeState(characterScene, getPath);

		setupRangedState(characterScene, getPath);

		setupFollowWallState();
		setupPatrolPositionState();
		setupPatrolDoorState();

		setupFollowCharacterState();

		var idleChild = patrolPositionState;
		if (idleMode == IdleMode.PatrolPosition)
		{
			patrolTransform = characterScene.Transform;
			idleChild = patrolPositionState;
		}

		if (idleMode == IdleMode.PatrolDoor)
		{
			patrolTransform = characterScene.Transform;
			patrolTransform = getTransformAwayFromWall();
			idleChild = patrolDoorState;
		}

		if (idleMode == IdleMode.FollowWall)
		{
			idleChild = followWallState;
		}

		var idleState = new CompoundState("Idle", [idleChild, followCharacterState], new StateCallbacks
		{
			onEnterAction = () => {
				if (mode == AggroMode.Ranged)
				{
					equipFirstGun(characterScene);
				}
				characterScene.speed.forceValue(speedIdle);
				currentTarget = null;
			},
			onProcessAction = (delta) =>
			{
				//characterScene.setGlobalMovementDirection(Vector3.Zero);
				tryToDetectTarget(delta);
				if (currentTarget != null)
				{
					modeHsm.handleEvent(targetSpotted);
				}
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(hitByProjectileEvent))
				{
					currentTarget = targetShootingAtMe;
					modeHsm.handleEvent(targetSpotted);
				}
			}
		}, 
		(e) =>
		{
			if (alliedCharacter != null)
			{
				return followCharacterState.getId();
			}
			return idleChild.getId();
		})
		.addTransition(idleChild.getId(), followCharacterState.getId(), allyAddedEvent);

		var checkUpOnBodyState = new AtomicState("CheckUpOnBody", new StateCallbacks
		{
			onEnterAction = () =>
			{
				characterScene.speed.forceValue(speedInvestigate);
				planPath(lastBody.Position);
			}, 
			onProcessAction = (delta) =>
			{
				var completed = followPath();
				if (completed)
				{
					if (lastBody.isUnconcious)
					{
						lastBody.wakeUp();
						modeHsm.handleEvent(bodyWokenUp);
						OnBodyWokenUp?.Invoke();
					}
				}
			}
		});

		var aggroChild = meleeState;

		if (mode == AggroMode.Ranged)
		{
			aggroChild = rangedState;
		}

		setupInvestigateState();

		var aggroState = new CompoundState("Aggro", [aggroChild], new StateCallbacks
		{
			onEnterAction = () =>
			{
				characterScene.addDisguiseCompromised(currentTarget.disguiseWearing.Value);
				characterScene.speed.forceValue(speedAgggro);
				timeTargetLost = 0;
			},
			onProcessAction = (delta) =>
			{
				characterScene.addDisguiseCompromised(currentTarget.disguiseWearing.Value);
				timeTargetLost += delta;
				if (timeTargetLost > timeToDeaggro)
				{
					modeHsm.handleEvent(targetLost);
				}
				if (currentTarget.isDead)
				{
					modeHsm.handleEvent(targetLost);
				}
				lastIsTargetVisible = false;
				if (isTargetVisible())
				{
					timeTargetLost = 0;
					lastIsTargetVisible = true;
				}
			}
		});



		modeHsm = new CompoundState("Mode", [idleState, aggroState, investigateState, checkUpOnBodyState])
			.addTransition(idleState.getId(), aggroState.getId(), targetSpotted)
			.addTransition(aggroState.getId(), idleState.getId(), targetLost)
			.addTransition(idleState.getId(), investigateState.getId(), noiseHeard)
			.addTransition(investigateState.getId(), idleState.getId(), investigationOver)
			.addTransition(investigateState.getId(), aggroState.getId(), targetSpotted)
			.addTransition(idleState.getId(), checkUpOnBodyState.getId(), bodySeen)
			.addTransition(investigateState.getId(), checkUpOnBodyState.getId(), bodySeen)
			.addTransition(checkUpOnBodyState.getId(), idleState.getId(), bodyWokenUp)
			.addTransition(aggroState.getId(), idleState.getId(), allyAddedEvent)
			;

		modeHsm.enterInitial();
	}

	private Event followTargetAwayEvent = new Event("FollowTargetAway");
	private Event followTargetReached = new Event("FollowTargetReached");
	private float distanceToMoveToFollowTarget = 5;
	private float distanceToStayFollowTarget = 3;
	public void setupFollowCharacterState()
	{
		var stayClose = new AtomicState("Stay Close", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				characterScene.setGlobalMovementDirection(Vector3.Zero);
				if(alliedCharacter.GlobalPosition.DistanceTo(characterScene.GlobalPosition) > distanceToMoveToFollowTarget)
				{
					modeHsm.handleEvent(followTargetAwayEvent);
				}
			}
		});
		var moveNear = new AtomicState("Move Near", new StateCallbacks
		{
			onEnterAction = () =>
			{
				planPath(alliedCharacter.GlobalPosition);
			},
			onProcessAction = (delta) =>
			{
				faceVelocity();
				var completed = followPath();
				if (completed ||
					alliedCharacter.GlobalPosition.DistanceTo(characterScene.GlobalPosition) < distanceToStayFollowTarget)
				{
					modeHsm.handleEvent(followTargetReached);
				}
			}
		});

		followCharacterState = new CompoundState("FollowCharacter", [stayClose, moveNear])
			.addTransition(stayClose.getId(), moveNear.getId(), followTargetAwayEvent)
			.addTransition(moveNear.getId(), stayClose.getId(), followTargetReached);
	}

	public static readonly float[] patrolRotations =
    {
        0,
        Mathf.Pi/2,
        Mathf.Pi,
        3/2 * Mathf.Pi,
    };

	private Vector3 currentPatrolDirection = Vector3I.Forward;
	private Vector3I targetTile;

	private Event initialSpawnReached = new Event("InitialSpawnReached");
	private void setupFollowWallState()
	{
		var reachInitialSpawn = new AtomicState("Reach Initial Spawn", new StateCallbacks
		{
			onEnterAction = () =>
			{
				planPath(spawnPosition);
			},
			onProcessAction = (delta) =>
			{
				faceVelocity();
				var completed = followPath();
				if (completed)
				{
					modeHsm.handleEvent(initialSpawnReached);
				}
			}
		});
		var patrolRoom = new AtomicState("Patrol", new StateCallbacks
		{
			onEnterAction = () =>
			{
				updatePatrolDirection();
			},
			onProcessAction = (delta) =>
			{
				DebugDraw2D.SetText("target dir", currentPatrolDirection.ToString());
				DebugDraw2D.SetText("target tile", targetTile.ToString());
				DebugDraw3D.DrawSphere(MathUtils.Functions.GetCenteredPositionFromGridIdx(targetTile, Vector3.One), 0.05f);
				var targetTilePos = MathUtils.Functions.GetCenteredPositionFromGridIdx(targetTile, Vector3.One)+ Vector3.Down/2;
				if (characterScene.GlobalPosition.DistanceTo(targetTilePos) < 0.2)
				{
					updatePatrolDirection();
				}
				characterScene.setGlobalMovementDirection(characterScene.GlobalPosition.DirectionTo(targetTilePos));
				faceVelocity();
			}
		});

		followWallState = new CompoundState("Patrol Room", [reachInitialSpawn, patrolRoom])
			.addTransition(reachInitialSpawn.getId(), patrolRoom.getId(), initialSpawnReached);
	}

	private IState patrolPositionState;
	private void setupPatrolPositionState()
	{
		patrolPositionState = new AtomicState("PatrolPosition", new StateCallbacks
		{
			onEnterAction = () =>
			{
				planPath(patrolTransform.Origin);
			},
			onProcessAction = (delta) =>
			{
				var completed = followPath();
				if (completed)
				{
					characterScene.setDesiredHeading(patrolTransform.Basis.Z);
					return;
				}
				faceVelocity();
			} 
		});
	}
	private IState patrolDoorState;
	private CharacterScene currentTrespassingTarget;

	private Event doorToPatrolReached = new Event("DoorToPatrolReached");
	private void setupPatrolDoorState()
	{
		var reachPatrolPosition = new AtomicState("ReachDoorPatrolPosition", new StateCallbacks
		{
			onEnterAction = () =>
			{
				planPath(patrolTransform.Origin);
			},
			onProcessAction = (delta) =>
			{
				var completed = followPath();
				if (completed)
				{
					characterScene.setDesiredHeading(patrolTransform.Basis.Z);
					modeHsm.handleEvent(doorToPatrolReached);
					return;
				}
				faceVelocity();
			} 
		});
		var monitorDoor = new AtomicState("MonitorDoor", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				currentTrespassingTarget = null;
				foreach (var target in visibleCharacters)
				{
					if (isNearTrespassingZone(target))
					{
						currentTrespassingTarget = target;
					}
				}
				if (currentTrespassingTarget != null)
				{
					faceTarget(currentTrespassingTarget);
					if (isInTrespassingZone(currentTrespassingTarget))
					{
						currentTarget = currentTrespassingTarget;
					}
				}
				else
				{
					characterScene.setDesiredHeading(patrolTransform.Basis.Z);
				}
			}
		});


		patrolDoorState = new CompoundState("PatrolDoor", [reachPatrolPosition, monitorDoor])
			.addTransition(reachPatrolPosition.getId(), monitorDoor.getId(), doorToPatrolReached);
	}
	private bool wasFollowingWall;

	private bool isTileWalkableForRoomPatrol(Vector3I tile)
	{
		if (!isTileWalkable(tile))
		{
			return false;
		}
		var info = getTileDoorInfo(tile); 
		if (info == null)
		{
			return true;
		}
		return false;
	}

	private Vector3I getCurrentCell()
	{
		return MathUtils.Functions.GetGridIdxFromPos(characterScene.GlobalPosition, Vector3.One);
		
	}

	private Transform3D getTransformAwayFromWall()
	{
		var currentTile = getCurrentCell();
		var wallTile = Vector3I.Zero;
		foreach (var tile in Functions.getNeighbours4XZ(currentTile))
		{
			if (!isTileWalkable(tile))
			{
				wallTile = tile;
				break;
			}
		}	
		var origin = characterScene.GlobalPosition;
		var vecIntoWall = wallTile - currentTile;
		var transform = new Transform3D(Basis.Identity, origin).LookingAt(origin - vecIntoWall, null, true);

		return transform;
	} 

	private void updatePatrolDirection()
	{
		var currentTile = getCurrentCell();
		var tileToRight = currentTile + MathUtils.Functions.toVec3I(currentPatrolDirection.Rotated(Vector3.Up, 3*Mathf.Pi/2));
		var tileForward = currentTile + MathUtils.Functions.toVec3I(currentPatrolDirection);
		if (!isTileWalkableForRoomPatrol(tileForward))
		{
			targetTile = Enumerable.Range(0, 4)
					.Select((rotid) => MathUtils.Functions.toVec3I(currentPatrolDirection.Rotated(Vector3.Up, patrolRotations[rotid])))
					.Where((dir) => 
					{
						return isTileWalkableForRoomPatrol(currentTile + dir);
					}
					).FirstOrDefault(Vector3I.Zero) + currentTile;
			Debug.Assert(targetTile != currentTile);
			currentPatrolDirection = targetTile - currentTile;
			return;
		}


		if (isTileWalkableForRoomPatrol(tileToRight))
		{
			if (wasFollowingWall)
			{
				targetTile = tileToRight;
				wasFollowingWall = false;
				currentPatrolDirection = tileToRight - currentTile;
			}
			else
			{
				targetTile = tileForward;
				// wasFollowingWall = true;		
			}
			return;
		}
		targetTile = tileForward;
		wasFollowingWall = true;
	}

	public float timeToWaitOnInvestigate = 2f;
	public INode btInvestigate;

	private void setupInvestigateState()
	{
		btInvestigate = BT.NonReactive.Sequence([
			new BT.Task((delta) => {
				var completed = followPath();
				if (completed)
				{
					return BT.Status.Success;
				}
				return BT.Status.Running;
			}, "FollowPath"),
			BT.Wait.Constant(timeToWaitOnInvestigate)
		]);

		investigateState = new AtomicState("Investigate", new StateCallbacks
		{
			onEnterAction = () =>
			{
				characterScene.speed.forceValue(speedInvestigate);
				planPath(lastNoisePos);
			},
			onExitAction = () =>
			{
				btInvestigate.abort();
			},
			onProcessAction = (delta) =>
			{
				tryToDetectTarget(delta);
				if (currentTarget != null)
				{
					modeHsm.handleEvent(targetSpotted);
				}
				faceVelocity();
				var res = btInvestigate.tick(delta);
				if (res == Status.Success)
				{
					modeHsm.handleEvent(investigationOver);
				}
			}
		});
	}

	private void setupMeleeState(CharacterScene characterScene, Func<Vector3, Vector3, IEnumerable<Vector3>> getPath)
	{
		meleeState = new AtomicState("Melee", new StateCallbacks
		{
			onEnterAction = () =>
			{
				characterScene.requestSelectSlot(characterScene.inventory.getSlotIndices((x) => x.item.id == ItemId.Knife).First()); 
				planPath(currentTarget.GlobalPosition);
			},
			onProcessAction = (delta) =>
			{
				if (currentTarget.GlobalPosition.DistanceTo(lastTargetPosition) > distanceToReplan)
				{
					planPath(currentTarget.GlobalPosition);
				}
				if (characterScene.GlobalPosition.DistanceTo(currentTarget.GlobalPosition) < distanceToAttackMelee)
				{
					characterScene.requestShoot();
				}

				aimAtTarget();
				faceTarget();

				followPath();
			}
		});
	}

	private bool followPath()
	{
		if (currentPathIdx >= currentPath.Count)
		{
			characterScene.setGlobalMovementDirection(Vector3.Zero);
			return true;
		}
		var tileIdx = MathUtils.Functions.GetGridIdxFromPos(currentPath[currentPathIdx], Vector3.One);
		var doorInfo = getTileDoorInfo(tileIdx);
		if (doorInfo != null)
		{
			openDoor(tileIdx);
		}

		characterScene.setGlobalMovementDirection(characterScene.GlobalPosition.DirectionTo(currentPath[currentPathIdx]));
		if (characterScene.GlobalPosition.DistanceTo(currentPath[currentPathIdx]) < distanceToWaypointReached)
		{
			currentPathIdx += 1;
		}

		return false;
	}

	private Event targetObstructed = new Event("TargetObstructed");
	private Event pathCompleted = new Event("PathCompleted");

	private float desiredShootingRange = 4;

	private void setupRangedState(CharacterScene characterScene, Func<Vector3, Vector3, IEnumerable<Vector3>> getPath)
	{
		var moveToNewTargetPosition = new AtomicState("MoveToNewTargetingPosition", new StateCallbacks
		{
			onEnterAction = () =>
			{		
				var targetingPosition = getTargetingPosition(characterScene.GlobalPosition, currentTarget.GlobalPosition, desiredShootingRange); 
				var target = currentTarget.GlobalPosition;
				if (targetingPosition != null)
				{
					target = targetingPosition.Value;
				}
				if (targetingPosition == null)
				{
					GD.Print("No target position found");
				}
				planPath(target);
			},
			onProcessAction = (delta) =>
			{
				faceTarget();
				var completed = followPath();
				if (completed)
				{
					modeHsm.handleEvent(pathCompleted);
				}
			}
		});

		var shootTarget = new AtomicState("ShootTarget", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				aimAtTarget();
				faceTarget();

				characterScene.setGlobalMovementDirection(Vector3.Zero);

				characterScene.requestShoot();
				if (!checkCanShoot(characterScene.GlobalPosition, currentTarget.getHeadPositionFirstPerson()))
				{
					modeHsm.handleEvent(targetObstructed);
				}
			}
		});

		rangedState = new CompoundState("Ranged", [moveToNewTargetPosition, shootTarget], new StateCallbacks
		{
			onEnterAction = () =>
			{
				OnRangedAggro?.Invoke(true);
			},
			onExitAction = () =>
			{
				OnRangedAggro?.Invoke(false);
			}
		})
			.addTransition(moveToNewTargetPosition.getId(), shootTarget.getId(), pathCompleted)
			.addTransition(shootTarget.getId(), moveToNewTargetPosition.getId(), targetObstructed);
	}

	private static async void equipFirstGun(CharacterScene characterScene)
	{
		var gunId = characterScene.inventory.getSlotIndices((x) => x.item.isGun).First();
		characterScene.requestSelectSlot(gunId);

		var millis = (int)(characterScene.equipDuration * 1100);
		await System.Threading.Tasks.Task.Delay(millis);
		var arrId = characterScene.inventory.getSlotIndices((x) => x.item.id == ItemId.Arrow).First();
		characterScene.requestSelectSlot(arrId);
	}


	private void aimAtTarget()
	{
		var desiredAimDirection = characterScene.getHeadPositionFirstPerson().DirectionTo(currentTarget.getDetectPosition());
		characterScene.setDesiredAimDirection(desiredAimDirection);
	}

	private void faceTarget(CharacterScene target=null)
	{
		var finalTarget = currentTarget;
		if(target != null)
		{
			finalTarget = target;
		}
		var desiredHeading = (characterScene.GlobalPosition.DirectionTo(finalTarget.GlobalPosition) * new Vector3(1, 0, 1)).Normalized();
		characterScene.setDesiredHeading(desiredHeading);
	}

	private void faceVelocity()
	{
		var desiredHeading = (characterScene.GlobalPosition.DirectionTo(characterScene.GlobalPosition + characterScene.lastGlobalMovementDirection) * new Vector3(1, 0, 1)).Normalized();
		characterScene.setDesiredHeading(desiredHeading);
	}

	private float offset = 0.1f;
	private void planPath(Vector3 targetPos)
	{
		currentPath = getPath(characterScene.GlobalPosition + Vector3.Up*offset, targetPos).ToList();
		lastTargetPosition = targetPos;
		currentPathIdx = 0;
	}


	public void process(float delta)
	{
		if (characterScene.isDead || characterScene.isUnconcious)
		{
			return;
		}

		modeHsm.onProcess(delta);
		if (currentPath.Count == 0)
		{
			return;
		}
		foreach (int i in Enumerable.Range(0, currentPath.Count-1))
		{
			DebugDraw3D.DrawLine(currentPath[i], currentPath[i+1], Colors.Red);
		}
	}

	private Vector3 lastNoisePos;
	public void alertNoise(Vector3 pos)
	{
		lastNoisePos = pos;
		modeHsm.handleEvent(noiseHeard);
	}

	private CharacterScene lastBody;
	public void alertBody(CharacterScene characterScene)
	{
		lastBody = characterScene;
		modeHsm.handleEvent(bodySeen);
	}

	private List<CharacterScene> visibleCharacters;

	private Dictionary<int, float> charactersVisibleTime = [];

	private float maxPercToSetTarget = 1;
	private float maxPercIncreaseSpeed = 1.0f;
	private bool tryToDetectTarget(float delta)
	{
		visibleCharacters = aiVision.CollectVisibleTargets().Select((x) => (x as HitBox3D).GetParent() as CharacterScene).Where((x) => x != characterScene && ! x.isDead).ToList();
		if (visibleCharacters.Count == 0)
		{
			foreach (var (id, val) in charactersVisibleTime)
			{
				resetTimeVisible(id);
			}
			return false;
		}
		var targets = visibleCharacters.Where((x) => isTarget(characterScene, x));

		foreach (var target in targets)
		{
			var distanceToTarget = target.GlobalPosition.DistanceTo(characterScene.GlobalPosition);
			var percIncreaseSpeed = (1 - distanceToTarget/maxVisRange) * maxPercIncreaseSpeed;
			addTimeVisible(target.id, delta * percIncreaseSpeed);
			if (charactersVisibleTime[target.id] > maxPercToSetTarget)
			{
				currentTarget = target;
				resetTimeVisible(target.id);
				return true;
			}
		}

		return false;
	}

	private void addTimeVisible(int characterid, float delta)
	{
		if (!charactersVisibleTime.TryGetValue(characterid, out var val))
		{
			charactersVisibleTime[characterid] = delta;
			return;	
		}
		charactersVisibleTime[characterid] += delta;
		OnPercVisibleTargetChanged?.Invoke(characterid, charactersVisibleTime[characterid]/maxPercToSetTarget);
	}

	private void resetTimeVisible(int characterid)
	{
		charactersVisibleTime[characterid] = 0;
		OnPercVisibleTargetChanged?.Invoke(characterid, 0);
	}

	public void alertIllegalAction(CharacterScene who, bool checkVisible=true)
	{
		if (checkVisible && !visibleCharacters.Contains(who))
		{
			return;
		}
		characterScene.addDisguiseCompromised(who.disguiseWearing.Value);
		currentTarget = who;
	}

	public bool checkCanSeeCharacter(CharacterScene characterScene)
	{
		return visibleCharacters.Contains(characterScene);
	}


	private bool isTargetVisible()
	{
		return aiVision.CollectVisibleTargets().Select((x) => (x as HitBox3D).GetParent() as CharacterScene).Any((x) => x == currentTarget);
	}
}