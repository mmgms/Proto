using Godot;
using HSM;
using System;

public partial class DoorScene : Node3D
{
	[Export]
	public Interactable3D interactable3D;
	[Export]
	public Node3D pivot;
	[Export]
	public bool editorIsLocked;
	[Export]
	public Definitions.KeyId editorKeyId;


	public CompoundState hsm;
	private Event openRequest = new Event("OpenRequest");
	private Event closeRequest = new Event("CloseRequest");

	private Event unlockRequest = new Event("unlockRequest");
	private Event unlockedEvent = new Event("unlocked");

	private Event lockRequest = new Event("lockRequest");

	public bool isOpen;
	public bool isClosed;
	public bool isLocked;

	public Definitions.KeyId? keyId;

	public void setup(Transform3D transform3D, Definitions.KeyId? keyId, bool startLocked)
	{
		this.keyId = keyId;
		this.GlobalTransform = transform3D;

		var open = new AtomicState("Open", new StateCallbacks
		{
			onEnterAction = () => 
			{
				isOpen = true;
				pivot.RotationDegrees = pivot.RotationDegrees with {Y = 90};
			},
			onExitAction = () => isOpen = false,
		});

		var locked = new AtomicState("Locked", new StateCallbacks
		{
			onEnterAction = () => isLocked = true,
			onExitAction = () => {isLocked = false; hsm.handleEvent(unlockedEvent);},
		});

		var unlocked = new AtomicState("UnLocked", new StateCallbacks
		{
		});

		var closed = new CompoundState("Closed", [unlocked, locked], new StateCallbacks
		{
			onEnterAction = () => 
			{
				isClosed = true;
				pivot.RotationDegrees = pivot.RotationDegrees with {Y = 0};	
			},
			onExitAction = () => isClosed = false,
		})
			.addTransition(unlocked.getId(), locked.getId(), lockRequest)
			.addTransition(locked.getId(), unlocked.getId(), unlockRequest);

		hsm = new CompoundState("Hsm", [closed, open])
			.addTransition(open.getId(), closed.getId(), closeRequest)
			.addTransition(closed.getId(), open.getId(), openRequest, true, () => !isLocked)
			.addTransition(closed.getId(), open.getId(), unlockedEvent);
		
		hsm.enterInitial();

		if (startLocked)
		{
			hsm.handleEvent(lockRequest);
		}
	}

	public void requestOpen()
	{
		hsm.handleEvent(openRequest);
	}

	public void requestClose()
	{
		hsm.handleEvent(closeRequest);
	}

	
	public void requestLock()
	{
		hsm.handleEvent(lockRequest);
	}

	public void requestUnlock()
	{
		hsm.handleEvent(unlockRequest);
	}

	public void process(float delta)
	{
		hsm.onProcess(delta);
	}
}
