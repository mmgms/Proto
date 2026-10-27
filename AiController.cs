using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HSM;

public class AiController
{
	

	private CharacterScene characterScene;

	public CompoundState modeHsm;

	private Event targetSpotted = new Event("TargetSpotted");
	private Event targetLost = new Event("TargetLost");

	public AiVision3D aiVision;
	public float maxVisRange = 10;
	public float maxVisRangeClose = 1.5f;
	public float visionConeDeg = 45;
	private Func<CharacterScene, bool> isTarget;
	private Func<Vector3, float, float, Vector3?> getTargetingPosition;
	private Func<Vector3, Vector3, IEnumerable<Vector3>> getPath;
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

	private IState meleeState;

	private bool lastIsTargetVisible;

	public enum Mode {Melee, Ranged}

	public AiController(CharacterScene characterScene, Mode mode, 
		Func<CharacterScene, bool> isTarget, Func<Vector3, Vector3, IEnumerable<Vector3>> getPath, Func<Vector3, float, float, Vector3?> getTargetingPosition)
	{
		this.isTarget = isTarget;
		this.characterScene = characterScene;
		this.getPath = getPath;
		this.getTargetingPosition = getTargetingPosition;
		aiVision = new AiVision3D(characterScene.GetWorld3D(), Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer, () => characterScene.getHeadPosition());
		aiVision.AddShape(new AiVision3D.AiVision3DShapeCone(maxVisRange, visionConeDeg / 2).SetDirectionCallback(() => characterScene.getHeading()));
		aiVision.AddShape(new AiVision3D.AiVision3DShapeSphere(maxVisRangeClose));
		aiVision.SetAreaGetEndRaycastPosition((hb) => (hb.GetParent() as CharacterScene).getDetectPosition());

		
		setupMeleeState(characterScene, getPath);

		setupRangedState(characterScene, getPath);

		var idleState = new AtomicState("Idle", new StateCallbacks
		{
			onEnterAction = () => currentTarget = null,
			onProcessAction = (delta) =>
			{
				characterScene.setGlobalMovementDirection(Vector3.Zero);
				tryToDetectTarget();
				if (currentTarget != null)
				{
					modeHsm.handleEvent(targetSpotted);
				}
			}
		});

		var aggroChild = meleeState;
		if (mode == Mode.Ranged)
		{
			aggroChild = rangedState;
		}

		var aggroState = new CompoundState("Aggro", [aggroChild], new StateCallbacks
		{
			onEnterAction = () =>
			{
				timeTargetLost = 0;
			},
			onProcessAction = (delta) =>
			{
				timeTargetLost += delta;
				if (timeTargetLost > timeToDeaggro)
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



		modeHsm = new CompoundState("Mode", [idleState, aggroState])
			.addTransition(idleState.getId(), aggroState.getId(), targetSpotted)
			.addTransition(aggroState.getId(), idleState.getId(), targetLost);

	}

	private void setupMeleeState(CharacterScene characterScene, Func<Vector3, Vector3, IEnumerable<Vector3>> getPath)
	{
		meleeState = new AtomicState("Melee", new StateCallbacks
		{
			onEnterAction = () =>
			{
				characterScene.requestSelectSlot(characterScene.inventory.getSlotIndices((x) => x.id == ItemId.Knife).First()); 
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
					characterScene.requestAttack();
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

		characterScene.setGlobalMovementDirection(characterScene.GlobalPosition.DirectionTo(currentPath[currentPathIdx]));
		if (characterScene.GlobalPosition.DistanceTo(currentPath[currentPathIdx]) < distanceToWaypointReached)
		{
			currentPathIdx += 1;
		}

		return false;
	}

	private Event targetObstructed = new Event("TargetObstructed");
	private Event pathCompleted = new Event("PathCompleted");

	private float minRangeToShoot = 4;
	private float maxRangeToShoot = 5;

	private void setupRangedState(CharacterScene characterScene, Func<Vector3, Vector3, IEnumerable<Vector3>> getPath)
	{
		var moveToNewTargetPosition = new AtomicState("MoveToNewTargetingPosition", new StateCallbacks
		{
			onEnterAction = () =>
			{
				
				characterScene.requestSelectSlot(characterScene.inventory.getSlotIndices((x) => x.id == ItemId.RegularArrow).First());
				var targetingPosition = getTargetingPosition(currentTarget.getHeadPosition(), minRangeToShoot, maxRangeToShoot); 
				var target = currentTarget.GlobalPosition;
				if (targetingPosition != null)
				{
					DebugDraw3D.DrawSphere(targetingPosition.Value, 0.5f, Colors.Red, 10);
					target = targetingPosition.Value + Vector3.Down;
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

				characterScene.requestAttack();
				if (!lastIsTargetVisible)
				{
					modeHsm.handleEvent(targetObstructed);
				}
			}
		});

		rangedState = new CompoundState("Ranged", [moveToNewTargetPosition, shootTarget])
			.addTransition(moveToNewTargetPosition.getId(), shootTarget.getId(), pathCompleted)
			.addTransition(shootTarget.getId(), moveToNewTargetPosition.getId(), targetObstructed);
	}

	private void aimAtTarget()
	{
		var desiredAimDirection = characterScene.getHeadPosition().DirectionTo(currentTarget.getDetectPosition());
		characterScene.setDesiredAimDirection(desiredAimDirection);
	}

	private void faceTarget()
	{
		var desiredHeading = (characterScene.GlobalPosition.DirectionTo(currentTarget.GlobalPosition) * new Vector3(1, 0, 1)).Normalized();
		characterScene.setDesiredHeading(desiredHeading);
	}
	private void planPath(Vector3 targetPos)
	{
		currentPath = getPath(characterScene.GlobalPosition, targetPos).ToList();
		lastTargetPosition = targetPos;
		currentPathIdx = 0;
	}


	public void process(float delta)
	{
		if (characterScene.isDead)
		{
			return;
		}

		modeHsm.onProcess(delta);
		 
		foreach (int i in Enumerable.Range(0, currentPath.Count-1))
		{
			DebugDraw3D.DrawLine(currentPath[i], currentPath[i+1], Colors.Red);
		}
	}

	private bool tryToDetectTarget()
	{
		var nearbyCharacters = aiVision.CollectVisibleTargets().Select((x) => (x as HitBox3D).GetParent() as CharacterScene).Where((x) => x != characterScene);
		DebugDraw2D.SetText("nearbyCharacters", nearbyCharacters.Count().ToString());
		if (nearbyCharacters.Count() == 0)
		{
			return false;
		}
		var targets = nearbyCharacters.Where((x) => isTarget(x));
		currentTarget = targets.FirstOrDefault();
		return true;
	}

	private bool isTargetVisible()
	{
		return aiVision.CollectVisibleTargets().Select((x) => (x as HitBox3D).GetParent() as CharacterScene).Any((x) => x == currentTarget);
	}
}