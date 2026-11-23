using System;
using Godot;
using HSM;
using MathUtils;

public partial class IllegalItemDetectorScene: Node3D
{
	[Export]
	public AudioStreamPlayer3D audioStreamPlayer;
	
	private Func<Vector3I> getPlayerCell;
	private Func<bool> playerHasIllegalItems;

	private Vector3I ownCell;
	private IState modeHsm;
	private Event illegalItemDetected = new Event("IllegalItem");
	private Event alarmedEnter = new Event("AlarmedEnter");

	private float alarmDuration = 5;
	public void setup(Transform3D transform, Func<Vector3I> getPlayerCell, Func<bool> playerHasIllegalItems, Action alertAction)
	{
		this.Transform = transform;
		ownCell = Functions.GetGridIdxFromPos(transform.Origin, Vector3.One);
		this.getPlayerCell = getPlayerCell;
		this.playerHasIllegalItems = playerHasIllegalItems;

		var idleState = new AtomicState("Idle", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				var playerCell = getPlayerCell();
				if(playerCell == ownCell)
				{
					if (playerHasIllegalItems())
					{
						modeHsm.handleEvent(illegalItemDetected);
					}
				}
			}
		});
		var alarmedState = new AtomicState("Alarmed", new StateCallbacks
		{
			onEnterAction = () =>
			{
				modeHsm.handleEvent(alarmedEnter);
				alertAction();
				audioStreamPlayer.Play();
			},
			onExitAction = () =>
			{
				audioStreamPlayer.Stop();
			}
		});
		modeHsm = new CompoundState("Mode", [idleState, alarmedState])
			.addTransition(idleState.getId(), alarmedState.getId(), illegalItemDetected)
			.addTransition(alarmedState.getId(), idleState.getId(), alarmedEnter, true, null, alarmDuration)
			;
	}

	public void process(float delta)
	{
		modeHsm.onProcess(delta);
	}
}