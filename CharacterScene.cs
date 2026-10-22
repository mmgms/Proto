using Godot;
using HSM;
using System;

public partial class CharacterScene : Node3D
{
	
	[Export]
	public CharacterBody3D characterBody3D;

	public CompoundState movementHsm;

	private Event landedEvent = new Event("Landed");
	private Event jumpRequestEvent = new Event("JumpRequest");
	private Event climbRequestEvent = new Event("ClimbRequest");
	private Event climbEndedEvent = new Event("ClimbEnded");

	private Event ladderEnterEvent = new Event("LadderEnter");
	private Event ladderExitEvent = new Event("LadderExit");
	private Event ladderFallEvent = new Event("LadderFallEvent");
	private Event fellEvent = new Event("Fell");

	private Vector2 lastLocalMovementDirection;

	private Vector3 lastDesiredHeading;

	private float speed = 2;
	private float speedLadder = 1.5f;

	private float jumpSpeed = 5;

	private float accellGround = 10;
	private float accellAir = 2;

	private float accellLadder = 10;

	private float accellClimb = 2;

	private Vector3 gravity = Vector3.Down * 10;

	public struct ClimbInfo
	{
		public bool canClimb;
		public Vector3 endPostition;
	}

	private Func<ClimbInfo> getClimbInfo;
	private ClimbInfo latestClimbInfo;

	private Vector3 directionFacingLadder;

	public void setup(Func<ClimbInfo> getClimbInfo, Func<bool> isNearLadder, Func<Vector3, Vector3, bool> isFacingObstacle, Func<Vector3, Vector3> getDirectionIntoLadder)
	{
		this.getClimbInfo = getClimbInfo;
		characterBody3D.TopLevel = true;

		var groundedState = new AtomicState("Grounded", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				this.LookAt(this.GlobalPosition  + lastDesiredHeading);
				if (!characterBody3D.IsOnFloor())
				{
					if (isNearLadder())
					{
						directionFacingLadder = getDirectionIntoLadder(this.Position);
						movementHsm.handleEvent(ladderEnterEvent);
						return;	
					}
					movementHsm.handleEvent(fellEvent);
					return;
				}
				if (isNearLadder())
				{
					var facingObstacle = isFacingObstacle(getHeadPosition(), getHeading());
					if (facingObstacle && convertToGlobal(lastLocalMovementDirection).Dot(getHeading()) > 0)
					{
						var currentHeading = getHeading();
						var snappedxz = MathUtils.Funtions.GetRotationSnappedDirection(new Vector2(currentHeading.X, currentHeading.Z), MathF.PI/4);
						directionFacingLadder = new Vector3(snappedxz.X, 0, snappedxz.Y);
						movementHsm.handleEvent(ladderEnterEvent);
					}
				}
				applyVelocityCharacterBody(delta, lastLocalMovementDirection * speed, gravity, accellGround);
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(jumpRequestEvent))
				{
					applyImpulseVelocity(Vector3.Up * jumpSpeed);
				}
			}
		});

		var airborneState = new AtomicState("Airborne", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				if (characterBody3D.IsOnFloor())
				{
					movementHsm.handleEvent(landedEvent);
					return;
				}
				if (isNearLadder())
				{
					if (isFacingObstacle(getHeadPosition(), getHeading()) && convertToGlobal(lastLocalMovementDirection).Dot(getHeading()) > 0)
					{
						movementHsm.handleEvent(ladderEnterEvent);
					}
				}
				applyVelocityCharacterBody(delta, lastLocalMovementDirection * speed, gravity, accellAir);
			}
		});

		var ladderState = new AtomicState("Ladder", new StateCallbacks
		{
			onEnterAction = () =>
			{
				this.LookAt(this.Position + directionFacingLadder);				
			},
			onProcessAction = (delta) =>
			{
				if (lastLocalMovementDirection.Y > 0 && characterBody3D.IsOnFloor())
				{
					movementHsm.handleEvent(ladderExitEvent);
					return;
				}
				if (!isNearLadder())
				{
					movementHsm.handleEvent(ladderFallEvent);
				}
				applyVelocityCharacterBodyOnLadder(delta, lastLocalMovementDirection * speedLadder, accellLadder);
			}
		});

		var climbingState = new AtomicState("Climbing", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				this.GlobalPosition = this.GlobalPosition.MoveToward(latestClimbInfo.endPostition, delta * accellClimb);
				if (this.GlobalPosition.DistanceTo(latestClimbInfo.endPostition) < 0.1)
				{
					movementHsm.handleEvent(climbEndedEvent);		
				}
			},
			onExitAction = () =>
			{
				characterBody3D.Position = this.GlobalPosition;
			}
		});

		var controlledState = new CompoundState("Controlled", [groundedState, airborneState, ladderState], new StateCallbacks
		{
			onProcessAction = (delta) => {
				this.GlobalPosition = characterBody3D.GlobalPosition;
			}
		})
			.addTransition(groundedState.getId(), airborneState.getId(), jumpRequestEvent)
			.addTransition(groundedState.getId(), airborneState.getId(), fellEvent)
			.addTransition(airborneState.getId(), groundedState.getId(), landedEvent)
			.addTransition(groundedState.getId(), ladderState.getId(), ladderEnterEvent)
			.addTransition(airborneState.getId(), ladderState.getId(), ladderEnterEvent)
			.addTransition(ladderState.getId(), groundedState.getId(), ladderExitEvent)
			.addTransition(ladderState.getId(), airborneState.getId(), ladderFallEvent);

		
		movementHsm = new CompoundState("Movement", [controlledState, climbingState])
			.addTransition(controlledState.getId(), climbingState.getId(), climbRequestEvent, true, () =>
			{
				latestClimbInfo = getClimbInfo();
				return latestClimbInfo.canClimb;			
			})
			.addTransition(climbingState.getId(), controlledState.getId(), climbEndedEvent);
	}

	public void applyImpulseVelocity(Vector3 velocity)
	{
		characterBody3D.Velocity += velocity;
	}

	public void applyVelocityCharacterBody(float delta, Vector2 localVelocity, Vector3 gravity, float acell)
	{
		var currentVelocity = characterBody3D.Velocity;
		var currentVelocityXZ = new Vector2(currentVelocity.X, currentVelocity.Z);
		var globalDesVelocity = convertToGlobal(localVelocity);

		currentVelocityXZ = currentVelocityXZ.MoveToward(new Vector2(globalDesVelocity.X, globalDesVelocity.Z), delta * acell);

		currentVelocity.X = currentVelocityXZ.X;
		currentVelocity.Z = currentVelocityXZ.Y;

		currentVelocity += gravity * delta;

		characterBody3D.Velocity = currentVelocity;
		characterBody3D.MoveAndSlide();
	}

	private Vector3 convertToGlobal(Vector2 direction)
	{
		return this.GlobalBasis * new Vector3(direction.X, 0, direction.Y);
	}

	public void applyVelocityCharacterBodyOnLadder(float delta, Vector2 localVelocity, float acell)
	{
		var currentVelocity = characterBody3D.Velocity;
		var velocityGlobal = - this.GlobalBasis.Y * localVelocity.Y - characterBody3D.GlobalBasis.Y.Cross(getHeading()) * localVelocity.X; 

		currentVelocity = currentVelocity.MoveToward(velocityGlobal, delta * acell);

		characterBody3D.Velocity = currentVelocity;
		characterBody3D.MoveAndSlide();
	}

	public void process(float delta)
	{
		movementHsm.onProcess(delta);
	}

	public void requestJump()
	{
		movementHsm.handleEvent(jumpRequestEvent);
	}

	public void requestClimb()
	{
		movementHsm.handleEvent(climbRequestEvent);	
	}

	public void setLocalMovementDirection(Vector2 direction)
	{
		lastLocalMovementDirection = direction;
	}

	public void setDesiredHeading(Vector3 heading)
	{
		lastDesiredHeading = heading;
	}

	public Vector3 getHeadPosition()
	{
		return this.GlobalPosition + Vector3.Up * 1.7f;
	}

	public Vector3 getHeading()
	{
		return -this.GlobalBasis.Z;
	}
}
