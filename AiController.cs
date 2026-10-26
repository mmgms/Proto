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
	public float visionConeDeg = 45;
	private Func<CharacterScene, bool> isTarget;
	private CharacterScene currentTarget;

	private List<Vector3> currentPath;

	private int currentPathIdx = 0;
	private Vector3 lastTargetPosition;

	private float distanceToWaypointReached = 0.25f;
	private float distanceToReplan = 2f;

	private float timeToDeaggro = 5f;

	private float timeTargetLost;

	public AiController(CharacterScene characterScene, Func<CharacterScene, bool> isTarget, Func<Vector3, Vector3, IEnumerable<Vector3>> getPath )
	{
		this.isTarget = isTarget;
		this.characterScene = characterScene;
		aiVision = new AiVision3D(characterScene.GetWorld3D(), Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer, () => characterScene.getHeadPosition());
		aiVision.AddShape(new AiVision3D.AiVision3DShapeCone(maxVisRange, visionConeDeg/2).SetDirectionCallback(() => characterScene.getHeading()));
		aiVision.SetAreaGetEndRaycastPosition((hb) => (hb.GetParent() as CharacterScene).getDetectPosition());
		

		var idleState = new AtomicState("Idle", new StateCallbacks
		{
			onEnterAction = () => currentTarget = null,
			onProcessAction = (delta) =>
			{
				tryToDetectTarget();
				if (currentTarget != null)
				{
					modeHsm.handleEvent(targetSpotted);
				}
			}
		});
		var aggroState = new AtomicState("Aggro", new StateCallbacks
		{
			onEnterAction = () =>
			{
				planPath(characterScene, getPath);
				timeTargetLost = 0;
			},
			onProcessAction = (delta) =>
			{
				timeTargetLost += delta;
				if (timeTargetLost > timeToDeaggro)
				{
					modeHsm.handleEvent(targetLost);
				}
				if (isTargetVisible())
				{
					timeTargetLost = 0;
				}
				if (currentTarget.GlobalPosition.DistanceTo(lastTargetPosition) > distanceToReplan)
				{
					planPath(characterScene, getPath);
				}
				var desiredHeading = (characterScene.GlobalPosition.DirectionTo(currentTarget.GlobalPosition) * new Vector3(1, 0, 1)).Normalized();
				characterScene.setDesiredHeading(desiredHeading);
				if (currentPathIdx >= currentPath.Count)
				{
					characterScene.setGlobalMovementDirection(Vector3.Zero);
					return;
				}
				characterScene.setGlobalMovementDirection(characterScene.GlobalPosition.DirectionTo(currentPath[currentPathIdx]));
				if (characterScene.GlobalPosition.DistanceTo(currentPath[currentPathIdx]) < distanceToWaypointReached)
				{
					currentPathIdx += 1;
				}
			}
		});

		modeHsm = new CompoundState("Mode", [idleState, aggroState])
			.addTransition(idleState.getId(), aggroState.getId(), targetSpotted)
			.addTransition(aggroState.getId(), idleState.getId(), targetLost);

	}

	private void planPath(CharacterScene characterScene, Func<Vector3, Vector3, IEnumerable<Vector3>> getPath)
	{
		currentPath = getPath(characterScene.GlobalPosition, currentTarget.GlobalPosition).ToList();
		lastTargetPosition = currentTarget.GlobalPosition;
		currentPathIdx = 0;
	}


	public void process(float delta)
	{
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