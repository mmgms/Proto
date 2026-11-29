using GenericUtils;
using Godot;
using HSM;
using Inventories;
using System;
using System.Collections.Generic;

public partial class CharacterScene : Node3D
{
	public delegate void InventorySlotChanged();
	public event InventorySlotChanged OnInventorySlotChaged;

	public delegate void DisguiseChanged();
	public event DisguiseChanged OnDisguiseChanged;

	public delegate void DisguiseCompromisedAdded(DisguiseType disguiseType);
	public event DisguiseCompromisedAdded OnDisguiseCompromisedAdded;

	public delegate void ChargingThrow();
	public event ChargingThrow OnChargingThrow;
	public delegate void UnchargeThrow();
	public event UnchargeThrow OnUnChargeThrow;

	public delegate void Aim(Gun gun);
	public event Aim OnAim;
	public delegate void UnAim();
	public event UnAim OnUnAim;

	public delegate void Dead();
	public event Dead OnDead;

	public delegate void Unconcious();
	public event Unconcious OnUnconcious;

	[Export]
	public CharacterBody3D characterBody3D;
	[Export]
	public HitBox3D hitBoxHead;
	[Export]
	public HitBox3D hitBoxBody;

	[Export]
	public Interactable3D interactable3D;

	public CompoundState movementHsm;

	public CompoundState crouchHsm;
	public CompoundState combatHsm;
	public CompoundState modeHsm;

	private Event landedEvent = new Event("Landed");
	private Event jumpRequestEvent = new Event("JumpRequest");
	private Event climbRequestEvent = new Event("ClimbRequest");
	private Event climbEndedEvent = new Event("ClimbEnded");

	private Event ladderEnterEvent = new Event("LadderEnter");
	private Event ladderExitEvent = new Event("LadderExit");

	private Event ropeEnterEvent = new Event("RopeEnter");
	private Event ropeExitEvent = new Event("RopeExit");

	private Event ladderFallEvent = new Event("LadderFallEvent");
	private Event fellEvent = new Event("Fell");

	private Event deadEvent = new Event("Dead");
	private Event knockedOutEvent = new Event("Ko");
	private Event wokenUpEvent = new Event("WokenUp");

	private Event crouchRequestEvent = new Event("Crouch");
	private Event unCrouchRequestEvent = new Event("UnCrouch");
	private Event crouchToggleRequestEvent = new Event("CrouchToggle");

	private Vector3 lastKnockBackVelocity;
	private Event knockBackEvent = new Event("KnockBack");

	private Vector2 lastLocalMovementDirection;
	public Vector3 lastGlobalMovementDirection;

	private Vector3 lastDesiredHeading;

	public Vector3 lastDesiredAimDirection;

	private const float baseSpeed = 2;
	public Stat speed = new Stat(baseSpeed, baseSpeed, float.PositiveInfinity);
	private float speedLadder = 1.5f;

	private float angVelRope = 0.5f;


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

	private Vector3 lastIntoLadderDirection;
	private Action<Gun, ItemSlot, Vector3, Vector3> shootProjectileAction;
	private Action<ItemSlot> useItemAction;
	private Action<ItemSlot, Vector3, Vector3, CharacterScene> throwAction;
	private Action<Item, Vector3, Vector3> meleeAttack;
	private Func<Vector3, Vector3, float, CharacterScene> getCharacterThrowLockon;

	private Vector3 lastRopeTopPosition;
	private Vector3 lastRopeBottomPosition;

	public class ItemSlot
	{
		public Item item;
		public int itemSceneControlledId;
		
	} 
	public int maxInventoryCapacity = 6;
	public LimitedSizeInventory<ItemSlot> inventory;
	public HashSet<Definitions.KeyId> keys = [];
	private float headHeightStanding = 1.7f;
	private float centerOfBodyHeightStanding = 1.5f;

	private float headHeightCrouching = 1.2f;
	private float centerOfBodyHeightCrouching = 0.7f;

	private float headHeight;
	private float centerOfBodyHeight;

	public Stat hp;

	public int currentSelectedGunSlot = -1;
	public int currentSelectedItemSlot = -1;

	public enum MovementMode {Player, Npc}

	public int id;

	public CharacterModel characterModel;

	public enum DisguiseType {Civilian, Guard}
	public DisguiseType? disguiseWearing {get; private set;} = null;
	public DisguiseType? groundCharacterType;

	private HashSet<DisguiseType> disguisedCompromised = [];

	public bool takeExplosionDamage = true;

	public void addKey(Definitions.KeyId keyId)
	{
		keys.Add(keyId);
	}

	public bool hasKey(Definitions.KeyId keyId)
	{
		return keys.Contains(keyId);
	}

	public void addItem(Item item, int slot, int amount=1, int sceneControlledId=-1)
	{
		inventory.addItem(new ItemSlot{item=item, itemSceneControlledId=sceneControlledId}, slot, amount);
	}

	public bool isDisguiseCompromised(DisguiseType disguiseType)
	{
		return disguisedCompromised.Contains(disguiseType);
	}

	public void addDisguiseCompromised(DisguiseType disguiseType)
	{
		var added = disguisedCompromised.Add(disguiseType);
		if (added)
		{
			OnDisguiseCompromisedAdded?.Invoke(disguiseType);
		}
	}

	public void setDisguise(DisguiseType? disguiseType)
	{
		disguiseWearing = disguiseType;
		OnDisguiseChanged?.Invoke();
	}

	public void setup(int id, DisguiseType disguise, Transform3D transform3D, CharacterModel scene, MovementMode movementMode, bool enableHeadHitbox, 
		Func<ClimbInfo> getClimbInfo, Func<bool> isNearLadder, Func<Vector3, Vector3, bool> isFacingObstacle, Func<Vector3, Vector3> getDirectionIntoLadder, 
		Action<Gun, ItemSlot, Vector3, Vector3> shootProjectileAction,
		Action<ItemSlot, Vector3, Vector3, CharacterScene> throwAction,
		Action<ItemSlot> useItemAction,
		Action<Item, Vector3, Vector3> meleeAttack,
		Func<Vector3, Vector3, float, CharacterScene> getCharacterThrowLockon
		)
	{
		this.id = id;
		interactable3D.SetEnabled(false);
		this.disguiseWearing = disguise;
		this.groundCharacterType = disguise;
		this.getCharacterThrowLockon = getCharacterThrowLockon;
		if (scene != null)
		{	
			AddChild(scene);
		}
		this.characterModel = scene;
		this.GlobalTransform = transform3D;
		inventory = new LimitedSizeInventory<ItemSlot>(maxInventoryCapacity, (a, b) => a.item.id == b.item.id, (x) => x.item.canBeStacked, (x) => int.MaxValue);
		
		if (characterModel != null)
		{
			setupHitboxesFromCharacterModel();
		}
		setupHp(enableHeadHitbox);
		this.shootProjectileAction = shootProjectileAction;
		this.useItemAction = useItemAction;
		this.throwAction = throwAction;
		this.meleeAttack = meleeAttack;
		this.getClimbInfo = getClimbInfo;
		characterBody3D.TopLevel = true;
		characterBody3D.Position = transform3D.Origin;
		setupCrouchHsm();
		if (movementMode == MovementMode.Player)
		{
			setupMovementHsmPlayer(getClimbInfo, isNearLadder, isFacingObstacle, getDirectionIntoLadder);
		}
		else
		{
			setupMovementHsmNpc();
		}
		setupCombatHsm();
		setupModeHsm();
	}
	
	private Node3D nodeToFollowHitBoxHead;
	private Node3D nodeToFollowHitBoxBody;

	private void setupHitboxesFromCharacterModel()
	{
		var (node, size) = characterModel.getHeadNodeAndSize();
		var collshape = hitBoxHead.GetChild(0) as CollisionShape3D;
		collshape.Transform = Transform3D.Identity;
		var shape = new BoxShape3D();
		shape.Size = size;
		collshape.Shape = shape;
		nodeToFollowHitBoxHead = node;

		var (nodeT, sizeT) = characterModel.getTorsoNodeAndSize();
		var collshapeT = hitBoxBody.GetChild(0) as CollisionShape3D;
		collshapeT.Transform = Transform3D.Identity;
		var shapeT = new BoxShape3D();
		shapeT.Size = sizeT;
		collshapeT.Shape = shapeT;
		nodeToFollowHitBoxBody = nodeT;

		hitBoxHead.TopLevel = true;
		hitBoxBody.TopLevel = true;

		var shapeInteractable = new SphereShape3D();
		shapeInteractable.Radius = sizeT.Y/2;

		var collShapeInt = interactable3D.GetChild(0) as CollisionShape3D;
		collShapeInt.Transform = Transform3D.Identity;
		collShapeInt.Shape = shapeInteractable;

		interactable3D.TopLevel = true;
		
	}

	private const float baseHp = 100;

	private Vector3? lastExplosionKnockback;
	private Vector3? lastHeadHitKnockback;
	private void setupHp(bool enableHeadHitbox)
	{
		hp = new Stat(baseHp, baseHp, baseHp);
		hitBoxBody.OnHit += (x) =>
		{
			var data = x as Definitions.DamageInfo;
			if (data.isExplosion)
			{
				lastKnockBackVelocity = data.explosionCenter.DirectionTo(getCenterOfBody()) * data.explosionKnockBack; 
				lastExplosionKnockback = lastKnockBackVelocity;
				movementHsm.handleEvent(knockBackEvent);

				if (takeExplosionDamage)
				{
					hp.increase(-data.damage);
					return;		
				}
				return;
			}
			hp.increase(-data.damage);
		};
		if (enableHeadHitbox)
		{
			hitBoxHead.OnHit += (x) =>
			{
				var data = x as Definitions.DamageInfo;
				if (data.isExplosion)
				{
					return;
				}
				if (data.isLethal)
				{
					if (data.addKnockbackOnProjectile)
					{
						lastHeadHitKnockback = data.projectileOrigin.DirectionTo(hitBoxHead.GlobalPosition) * data.projectileKnockBack;
					}
					hp.increase(-hp.value);
				}
				else
				{
					knockOut();
				}
			};
			
		}
		hp.OnChanged += (val) =>
		{
			if (val <= 0)
			{
				modeHsm.handleEvent(deadEvent);
			}
		};
	}

	public bool isDead;
	public bool isUnconcious;
	private void setupModeHsm()
	{
		var aliveState = new AtomicState("Alive", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				combatHsm.onProcess(delta);
				movementHsm.onProcess(delta);
				crouchHsm.onProcess(delta);
			}
		});
		var deadState = new AtomicState("Dead", new StateCallbacks
		{
			onEnterAction = () => 
			{
				isDead = true;
				if (characterModel != null)
				{
					characterModel.setRagdoll();
					if (lastExplosionKnockback != null)
					{
						characterModel.addImpulseToHips(lastExplosionKnockback.Value * 10);
					}
					if (lastHeadHitKnockback != null)
					{
						characterModel.addImpulseToHead(lastHeadHitKnockback.Value * 5);
					}
				}
				OnDead?.Invoke();
			},
			onProcessAction = (delta) =>
			{
				lastLocalMovementDirection = Vector2.Zero;
				lastGlobalMovementDirection = Vector3.Zero;
				movementHsm.onProcess(delta);
			}
		});
		var unconciousState = new AtomicState("Unconcious", new StateCallbacks
		{
			onEnterAction = () => 
			{
				isUnconcious = true;
				if (characterModel != null)
				{
					characterModel.setRagdoll();
				}
				OnUnconcious?.Invoke();
			},
			onExitAction = () =>
			{
				isUnconcious = false;
			}
		});
		modeHsm = new CompoundState("Mode", [aliveState, deadState, unconciousState])
			.addTransition(aliveState.getId(), deadState.getId(), deadEvent)
			.addTransition(aliveState.getId(), unconciousState.getId(), knockedOutEvent)
			.addTransition(unconciousState.getId(), aliveState.getId(), wokenUpEvent)
			.addTransition(unconciousState.getId(), deadState.getId(), deadEvent)
			;
	}

	public void knockOut()
	{
		modeHsm.handleEvent(knockedOutEvent);
	}

	public void wakeUp()
	{
		modeHsm.handleEvent(wokenUpEvent);
	}

	private Event shootRequestedEvent = new Event("ShootRequest");
	private Event useRequestEvent = new Event("UseRequest");
	private Event shootingEnterEvent = new Event("ShootingEnter");
	private Event usingItemEnterEvent = new Event("UsingItemEnter");
	private Event meleeAttackEnterEvent = new Event("MeleeEnter");
	private Event reloadEnterEvent = new Event("ReloadEnter");

	private Event throwChargeRequestEvent = new Event("ThrowCharge");
	private Event throwUnChargeRequestEvent = new Event("ThrowUnchargeRequest");
	private Event throwUnCharged = new Event("ThrowUncharged");
	private Event throwReleaseRequestEvent = new Event("ThrowReleased");
	private Event throwReleasedEnterEvent = new Event("ThrowReleasedEnter");
	private Event throwCompleted = new Event("ThrowCompleted");

	private Event aimRrequest = new Event("AimRequest");
	private Event unAimRrequest = new Event("UnAimrequest");

	private Event changeEquipmentRequest = new Event("changeEquipmentRequest");
	private Event equipEnter = new Event("EqipEnter");

	private float meleeAttackDuration = 1.0f;
	private float shootDuration = 0.1f;
	private float reloadDuration = 1.0f;

	private float throwDuration = 0.5f;

	private float throwMaxRange = 5;

	public float equipDuration = 0.2f;
	private float useDuration = 0.2f;

	public CharacterScene characterLockedOn;

	public bool canChangeEquipment;

	public delegate void Shooting(float duration);
	public event Shooting OnShooting;
	public delegate void Reloading(float duration);
	public event Reloading OnReloading;
	public delegate void ThrowReleased(float duration);
	public event ThrowReleased OnThrowReleased;
	public delegate void UsingItem(Item item, float duration);
	public event UsingItem OnUsingItem;
	public delegate void EquipItem(Item item, float duration);
	public event EquipItem OnEquipItem;

	private void setupCombatHsm()
	{
		var idle = new AtomicState("Idle", new StateCallbacks
		{
			onEnterAction = () =>
			{
				canChangeEquipment = true;
			},
			onExitAction = () =>
			{
				canChangeEquipment = false;
			}
		});
		
		var shooting = new AtomicState("Shooting", new StateCallbacks
		{
			onEnterAction = () =>
			{
				combatHsm.handleEvent(shootingEnterEvent);
				shootEquippedProjectile();
				OnShooting?.Invoke(shootDuration);
			}
		});
		var usingItem = new AtomicState("UsingItem", new StateCallbacks
		{
			onEnterAction = () =>
			{

				combatHsm.handleEvent(usingItemEnterEvent);
				var itemSlot = inventory.getItem(currentSelectedItemSlot);
				reduceCurrentItemAmount();
				useItemAction(itemSlot);
				
				lastSlotRequestIdx = currentSelectedItemSlot;

				OnUsingItem?.Invoke(itemSlot.item, useDuration);
			}
		});
		var reloadProjectile = new AtomicState("Reload", new StateCallbacks
		{
			onEnterAction = () =>
			{
				combatHsm.handleEvent(reloadEnterEvent);
				OnReloading?.Invoke(reloadDuration);
			}
		});

		var throwCharging = new AtomicState("ThrowCharging", new StateCallbacks
		{
			onEnterAction = () =>
			{
				OnChargingThrow?.Invoke();
			},
			onProcessAction = (delta) =>
			{
				characterLockedOn = getCharacterThrowLockon(getHeadPositionFirstPerson(), lastDesiredAimDirection, throwMaxRange);	
			},
			onExitAction = () =>
			{
				OnUnChargeThrow?.Invoke();			
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(throwUnChargeRequestEvent))
				{
					combatHsm.handleEvent(throwUnCharged);
				}
			}
		});

		var throwReleased = new AtomicState("ThrowReleased", new StateCallbacks
		{
			onEnterAction = () =>
			{
				var itemSlot = inventory.getItem(currentSelectedItemSlot);
				reduceCurrentItemAmount();
				throwAction(itemSlot, getThrowPosition(), getThrowDirection(), characterLockedOn);

				lastSlotRequestIdx = currentSelectedItemSlot;

				combatHsm.handleEvent(throwReleasedEnterEvent);
				OnThrowReleased?.Invoke(throwDuration);
			}
		});


		var throwing = new CompoundState("Throwing", [throwCharging, throwReleased])
			.addTransition(throwCharging.getId(), throwReleased.getId(), throwReleaseRequestEvent);

		var aiming = new AtomicState("Aiming", new StateCallbacks
		{
			onEnterAction = () =>
			{
				OnAim?.Invoke(getItemsInSlot(currentSelectedGunSlot).gunInfo);
			},

			onExitAction = () =>
			{
				OnUnAim?.Invoke();
			}
		});

		var equip = new AtomicState("Equip", new StateCallbacks
		{
			onEnterAction = () =>
			{
				combatHsm.handleEvent(equipEnter);	
				if (lastSlotRequestIdx == -1)
				{
					OnEquipItem?.Invoke(null, equipDuration);
					return;	
				}
				selectSlot(lastSlotRequestIdx);
				OnEquipItem?.Invoke(getItemEquipped(), equipDuration);
			}
		});

		combatHsm = new CompoundState("Combat", [idle, shooting, usingItem, reloadProjectile, throwing, aiming, equip])
			.addTransition(idle.getId(), shooting.getId(), shootRequestedEvent, true, canShoot)
			.addTransition(shooting.getId(), reloadProjectile.getId(), shootingEnterEvent, true, null, shootDuration)
			.addTransition(reloadProjectile.getId(), idle.getId(), reloadEnterEvent, true, null, reloadDuration)

			.addTransition(idle.getId(), throwing.getId(), throwChargeRequestEvent, true, () =>
			{
				return !isGunEquipped() && isItemEquipped() && getItemsInSlot(currentSelectedItemSlot).canBeThrown;
			})
			.addTransition(throwing.getId(), equip.getId(), throwReleasedEnterEvent, true, null, throwDuration)
			.addTransition(throwing.getId(), idle.getId(), throwUnCharged)

			.addTransition(idle.getId(), aiming.getId(), aimRrequest, true, isGunEquipped)
			.addTransition(aiming.getId(), shooting.getId(), shootRequestedEvent, true, canShoot)
			.addTransition(aiming.getId(), idle.getId(), unAimRrequest)

			.addTransition(idle.getId(), equip.getId(), changeEquipmentRequest)
			.addTransition(equip.getId(), idle.getId(), equipEnter, true, null, equipDuration)

			.addTransition(idle.getId(), usingItem.getId(), useRequestEvent, true, () =>
			{
				return !isGunEquipped() && isItemEquipped() && getItemsInSlot(currentSelectedItemSlot).canBeUsed;
			})
			.addTransition(usingItem.getId(), equip.getId(), usingItemEnterEvent, true, null, useDuration)

			;

		combatHsm.enterInitial();
	}

	private void reduceCurrentItemAmount()
	{
		inventory.removeItem(currentSelectedItemSlot);
		if (!inventory.isSlotUsed(currentSelectedItemSlot))
		{
			currentSelectedItemSlot = -1;
			OnInventorySlotChaged?.Invoke();
		}
	}

	private Item getItemEquipped()
	{
		if (isGunEquipped())
		{
			return getItemsInSlot(currentSelectedGunSlot);
		}
		return getItemsInSlot(currentSelectedItemSlot);
	}

	private bool canShoot()
	{
		return isGunEquipped() && isItemEquipped();
	}

	private bool isGunEquipped()
	{
		return currentSelectedGunSlot != -1 && getItemsInSlot(currentSelectedGunSlot) != null;
	}

	private bool isItemEquipped()
	{
		return currentSelectedItemSlot != -1 && getItemsInSlot(currentSelectedItemSlot) != null;
	}

	private Item getItemsInSlot(int slot)
	{
		if (!inventory.isSlotUsed(slot))
		{
			return null;
		}
		return inventory.getItem(slot).item;
	}

	private void setupCrouchHsm()
	{
		var standing = new AtomicState("Standing", new StateCallbacks
		{
			onEnterAction = () =>
			{
				headHeight = headHeightStanding;
				centerOfBodyHeight = centerOfBodyHeightStanding;
			}
		});
		var crouching = new AtomicState("Crouching", new StateCallbacks
		{
			onEnterAction = () =>
			{
				headHeight = headHeightCrouching;
				centerOfBodyHeight = centerOfBodyHeightCrouching;
			}
		});
		crouchHsm = new CompoundState("Crouch", [standing, crouching])
			.addTransition(standing.getId(), crouching.getId(), crouchRequestEvent)
			.addTransition(crouching.getId(), standing.getId(), unCrouchRequestEvent)
			.addTransition(standing.getId(), crouching.getId(), crouchToggleRequestEvent)
			.addTransition(crouching.getId(), standing.getId(), crouchToggleRequestEvent);
		crouchHsm.enterInitial();
	}

	private Vector3 positionTopAirborne;
	private float minDistancePerFallDamage = 3;
	private float hpLossPerDistance = 10;

	private void setupMovementHsmPlayer(Func<ClimbInfo> getClimbInfo, Func<bool> isNearLadder, Func<Vector3, Vector3, bool> isFacingObstacle, Func<Vector3, Vector3> getDirectionIntoLadder)
	{
		var groundedState = new AtomicState("Grounded", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				if (!lastDesiredHeading.IsZeroApprox())
				{
					this.LookAt(this.GlobalPosition + lastDesiredHeading);
				}
				if (!characterBody3D.IsOnFloor())
				{
					if (isNearLadder())
					{
						movementHsm.handleEvent(ladderEnterEvent);
						return;
					}
					movementHsm.handleEvent(fellEvent);
					return;
				}
				if (isNearLadder())
				{
					var facingObstacle = isFacingObstacle(getHeadPositionFirstPerson(), getHeading());
					if (facingObstacle && convertToGlobal(lastLocalMovementDirection).Dot(getHeading()) > 0)
					{
						movementHsm.handleEvent(ladderEnterEvent);
					}
				}
				applyVelocityCharacterBody(delta, lastLocalMovementDirection * speed.value, gravity, accellGround);
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(jumpRequestEvent))
				{
					applyImpulseVelocity(Vector3.Up * jumpSpeed);
				}
				if (e.Equals(unCrouchRequestEvent) || e.Equals(crouchRequestEvent) || e.Equals(crouchToggleRequestEvent))
				{
					crouchHsm.handleEvent(e);
				}
			},
			onExitAction = () => {crouchHsm.handleEvent(unCrouchRequestEvent);}
		});

		var airborneState = new AtomicState("Airborne", new StateCallbacks
		{
			onEnterAction = () =>
			{
				resetTopPositionFallDamage();
			},
			onProcessAction = (delta) =>
			{
				updateTopPositionFallDamage();
				if (characterBody3D.IsOnFloor())
				{
					movementHsm.handleEvent(landedEvent);
					return;
				}
				if (isNearLadder())
				{
					var facingObstacle = isFacingObstacle(this.Position, lastDesiredHeading);
					if (facingObstacle)
					{
						movementHsm.handleEvent(ladderEnterEvent);
					}
				}

				applyVelocityCharacterBody(delta, lastLocalMovementDirection * speed.value, gravity, accellAir);
			},
			onExitAction = () =>
			{
				applyFallDamage();
			}
		});

		var ladderState = new AtomicState("Ladder", new StateCallbacks
		{
			onEnterAction = () =>
			{
				lastIntoLadderDirection = getDirectionIntoLadder(this.Position);
				this.LookAt(this.Position + lastIntoLadderDirection);
			},
			onProcessAction = (delta) =>
			{
				if (converToDesiredHeadingGlobal(lastLocalMovementDirection).Dot(getHeading()) < 0 && characterBody3D.IsOnFloor())
				{
					movementHsm.handleEvent(ladderExitEvent);
					return;
				}
				if (!isNearLadder())
				{
					applyImpulseVelocity(lastIntoLadderDirection * 1);
					movementHsm.handleEvent(ladderFallEvent);
				}
				applyVelocityCharacterBodyOnLadder(delta, lastLocalMovementDirection * speedLadder, accellLadder);
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(jumpRequestEvent))
				{
					applyImpulseVelocity((-lastIntoLadderDirection * new Vector3(1, 0, 1) + Vector3.Up).Normalized() * jumpSpeed);
				}
			}
		});

		var ropeState = new AtomicState("Rope", new StateCallbacks
		{
			onEnterAction = () =>
			{
				var directionToRope = (this.GlobalPosition.DirectionTo(lastRopeTopPosition) * new Vector3(1, 0, 1)).Normalized();
				var positionY = GlobalPosition.Y;
				if(positionY > lastRopeTopPosition.Y - headHeight)
				{
					positionY = lastRopeTopPosition.Y - headHeight;
				}
				if (positionY < lastRopeBottomPosition.Y)
				{
					positionY = lastRopeBottomPosition.Y;
				}
				this.GlobalPosition = new Vector3(0, positionY, 0) + (lastRopeTopPosition - directionToRope * 0.2f) * new Vector3(1, 0, 1);
				characterBody3D.Position = this.GlobalPosition;
				this.LookAt(this.GlobalPosition + directionToRope);
			},
			onProcessAction = (delta) =>
			{
				this.LookAt(this.GlobalPosition + (this.GlobalPosition.DirectionTo(lastRopeTopPosition) * new Vector3(1, 0, 1)).Normalized());
				if(lastLocalMovementDirection.Y > 0 && characterBody3D.IsOnFloor())
				{
					movementHsm.handleEvent(ropeExitEvent);
					return;
				}
				applyVelocityCharacterBodyOnRope(delta, -speedLadder * lastLocalMovementDirection.Y, angVelRope * lastLocalMovementDirection.X, accellLadder);
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(jumpRequestEvent))
				{
					applyImpulseVelocity((lastDesiredHeading * new Vector3(1, 0, 1) + Vector3.Up).Normalized() * jumpSpeed);
				}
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

		var controlledState = new CompoundState("Controlled", [groundedState, airborneState, ladderState, ropeState], new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				this.GlobalPosition = characterBody3D.GlobalPosition;
			}
		})
			.addTransition(groundedState.getId(), airborneState.getId(), jumpRequestEvent)
			.addTransition(groundedState.getId(), airborneState.getId(), fellEvent)
			.addTransition(airborneState.getId(), groundedState.getId(), landedEvent)
			.addTransition(groundedState.getId(), ladderState.getId(), ladderEnterEvent)
			.addTransition(airborneState.getId(), ladderState.getId(), ladderEnterEvent)
			.addTransition(ladderState.getId(), groundedState.getId(), ladderExitEvent)
			.addTransition(ladderState.getId(), airborneState.getId(), ladderFallEvent)
			.addTransition(ladderState.getId(), airborneState.getId(), jumpRequestEvent)
			
			.addTransition(groundedState.getId(), ropeState.getId(), ropeEnterEvent)
			.addTransition(airborneState.getId(), ropeState.getId(), ropeEnterEvent)
			.addTransition(ropeState.getId(), airborneState.getId(), jumpRequestEvent)
			.addTransition(ropeState.getId(), groundedState.getId(), ropeExitEvent)

			.addTransition(ladderState.getId(), airborneState.getId(), knockBackEvent)
			.addTransition(ropeState.getId(), airborneState.getId(), knockBackEvent)
			;


		movementHsm = new CompoundState("Movement", [controlledState, climbingState], new StateCallbacks
		{
			onHandleEventAction = (e) =>
			{
				if (e.Equals(knockBackEvent))
				{
					applyImpulseVelocity(lastKnockBackVelocity);
				}
			}
		})
			.addTransition(controlledState.getId(), climbingState.getId(), climbRequestEvent, true, () =>
			{
				latestClimbInfo = getClimbInfo();
				return latestClimbInfo.canClimb;
			})
			.addTransition(climbingState.getId(), controlledState.getId(), climbEndedEvent)
			.addTransition(climbingState.getId(), controlledState.getId(), knockBackEvent)
			;
	}

	private void resetTopPositionFallDamage()
	{
		positionTopAirborne = Vector3.Down * float.PositiveInfinity;
	}


	private void applyFallDamage()
	{
		var distanceFell = Math.Abs(positionTopAirborne.Y - this.GlobalPosition.Y);
		if (distanceFell > minDistancePerFallDamage)
		{
			hp.increase(-distanceFell * hpLossPerDistance);
		}
	}


	private Vector3 currentVelocity;

	public Vector3 getCurrentVelocity()
	{
		return currentVelocity;
	}

	public void setupMovementHsmNpc()
	{
		var groundedState = new AtomicState("Grounded", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				if (!lastDesiredHeading.IsZeroApprox())
				{
					this.LookAt(this.GlobalPosition + lastDesiredHeading);
				}
				currentVelocity = lastGlobalMovementDirection * speed.value;
				this.GlobalPosition += currentVelocity * delta; 
			}
		});
		var airborneState = new AtomicState("Airborne", new StateCallbacks
		{
			onEnterAction = () =>
			{
				characterBody3D.GlobalPosition = this.GlobalPosition;
				resetTopPositionFallDamage();
			},
			onProcessAction = (delta) =>
			{
				updateTopPositionFallDamage();
				this.GlobalPosition = characterBody3D.GlobalPosition;
				if (characterBody3D.IsOnFloor())
				{
					movementHsm.handleEvent(landedEvent);
					return;
				}
				applyVelocityCharacterBody(delta, Vector2.Zero, gravity, accellAir);
			},
			onExitAction = () =>
			{
				applyFallDamage();
			}
		});

		movementHsm = new CompoundState("Mode", 
			[groundedState, airborneState], new StateCallbacks
			{
				onHandleEventAction = (e) =>
				{
					if (e.Equals(knockBackEvent))
					{
						applyImpulseVelocity(lastKnockBackVelocity);
					}
				}
			})
			.addTransition(groundedState.getId(), airborneState.getId(), knockBackEvent)
			.addTransition(airborneState.getId(), groundedState.getId(), landedEvent)
			;
	}

	private void updateTopPositionFallDamage()
	{
		if (this.GlobalPosition.Y > positionTopAirborne.Y)
		{
			positionTopAirborne = this.GlobalPosition;
		}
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

	private Vector3 converToDesiredHeadingGlobal(Vector2 direction)
	{
		var z = (lastDesiredHeading * new Vector3(1, 0, 1)).Normalized();
		var desiredHeadingBasis = new Basis(Vector3.Up.Cross(z),Vector3.Up, z);
		return desiredHeadingBasis * new Vector3(-direction.X, 0, -direction.Y);
		
	}

	public void applyVelocityCharacterBodyOnLadder(float delta, Vector2 localVelocity, float acell)
	{
		var currentVelocity = characterBody3D.Velocity; 

		var velocityGlobal = converToDesiredHeadingGlobal(localVelocity); 
		velocityGlobal = velocityGlobal.Rotated(getHeading().Cross(Vector3.Up).Normalized(), Mathf.Pi /2);			 

		currentVelocity = currentVelocity.MoveToward(velocityGlobal, delta * acell);

		characterBody3D.Velocity = currentVelocity;
		characterBody3D.MoveAndSlide();
	}

	public void applyVelocityCharacterBodyOnRope(float delta, float velocityY, float angularVelocity, float acell)
	{
		var currentVelocity = characterBody3D.Velocity;			 
		var lateralVelocity = angularVelocity * getHeading().Cross(Vector3.Up);

		var finalVelocityY = velocityY;

		if((getHeadPositionFirstPerson().Y + finalVelocityY*delta*acell) > lastRopeTopPosition.Y)
		{
			finalVelocityY = 0;
		}
		if((GlobalPosition.Y + finalVelocityY*delta*acell) < lastRopeBottomPosition.Y)
		{
			finalVelocityY = 0;
		}

		currentVelocity = currentVelocity.MoveToward(Vector3.Up * finalVelocityY + lateralVelocity, delta * acell);

		characterBody3D.Velocity = currentVelocity;
		characterBody3D.MoveAndSlide();
	}

	public void process(float delta)
	{
		if (nodeToFollowHitBoxBody != null)
		{
			hitBoxBody.GlobalTransform = nodeToFollowHitBoxBody.GlobalTransform;
			hitBoxHead.GlobalTransform = nodeToFollowHitBoxHead.GlobalTransform;
			interactable3D.GlobalPosition = nodeToFollowHitBoxBody.GlobalPosition;
		}
		modeHsm.onProcess(delta);
		speed.processTempChange(delta);
		//DebugDraw3D.DrawText(this.Position + Vector3.Up *2.3f, $"{hp.value}");
	}

	public void requestShoot()
	{
		combatHsm.handleEvent(shootRequestedEvent);
	}

	public void requestUse()
	{
		combatHsm.handleEvent(useRequestEvent);
	}

	private void shootEquippedProjectile()
	{
		var itemSlot = inventory.getItem(currentSelectedItemSlot);
		reduceCurrentItemAmount();
		shootProjectileAction(inventory.getItem(currentSelectedGunSlot).item.gunInfo, itemSlot, getHeadPositionFirstPerson(), lastDesiredAimDirection);
	}

	private void performMeleeAttack()
	{
		//meleeAttack(inventory.getItem(currentSelectedSlot), getHeadPosition(), lastDesiredAimDirection);
	}


	public void requestJump()
	{
		movementHsm.handleEvent(jumpRequestEvent);
	}

	public void requestClimb()
	{
		movementHsm.handleEvent(climbRequestEvent);	
	}

	public void requestClimbRope(Vector3 ropeTop, Vector3 ropeBottom)
	{
		lastRopeTopPosition = ropeTop;
		lastRopeBottomPosition = ropeBottom;
		movementHsm.handleEvent(ropeEnterEvent);	
	}

	public void setLocalMovementDirection(Vector2 direction)
	{
		lastLocalMovementDirection = direction;
	}

	public void setGlobalMovementDirection(Vector3 direction)
	{
		lastGlobalMovementDirection = direction;
	}

	public void setDesiredHeading(Vector3 heading)
	{
		lastDesiredHeading = heading;
	}

	public void setDesiredAimDirection(Vector3 aimDirection)
	{
		lastDesiredAimDirection = aimDirection;
	}

	public Vector3 getHeadPositionFirstPerson()
	{
		return this.GlobalPosition + Vector3.Up * headHeight;
	}

	public Vector3 getHeadPositionModel()
	{
		return hitBoxHead.GlobalPosition;
	}

	private Vector3 throwPosition;
	private Vector3 throwDirection;

	public void setThrowPositionDirection(Vector3 pos, Vector3 dir)
	{
		throwPosition = pos;
		throwDirection = dir;
	}

	public Vector3 getThrowPosition()
	{
		return throwPosition;
	}

	public Vector3 getThrowDirection()
	{
		return throwDirection;
	}

	public Vector3 getDetectPosition()
	{
		return getCenterOfBody();
	}
	public Vector3 getCenterOfBody()
	{
		return this.GlobalPosition + Vector3.Up * centerOfBodyHeight;
	}

	public Vector3 getHeading()
	{
		return -this.GlobalBasis.Z;
	}

	private int lastSlotRequestIdx;
	public void requestSelectSlot(int idx)
	{
		if (idx < 0 || idx > inventory.getCapacity()-1)
		{
			return;
		}
		if (currentSelectedItemSlot == idx)
		{
			return;
		}
		if (getItemsInSlot(idx) == null)
		{
			return;
		}
		lastSlotRequestIdx = idx;
		combatHsm.handleEvent(changeEquipmentRequest);
	}

	public void selectSlot(int idx)
	{
		var item = getItemsInSlot(idx);
		if (item == null)
		{
			return;
		}
		if (item.isGun)
		{
			if (currentSelectedGunSlot == idx)
			{
				currentSelectedGunSlot = -1;
				OnInventorySlotChaged?.Invoke();
				return;
			}
			currentSelectedGunSlot = idx;
			OnInventorySlotChaged?.Invoke();
			return;
		}

		currentSelectedItemSlot = idx;
		OnInventorySlotChaged?.Invoke();
	}

	public void requestCrouch()
	{
		movementHsm.handleEvent(crouchRequestEvent);
	}

	public void requestUnCrouch()
	{
		movementHsm.handleEvent(unCrouchRequestEvent);
	}

	public void requestCrouchToggle()
	{
		movementHsm.handleEvent(crouchToggleRequestEvent);
	}

	public void requestChargeThrow()
	{
		combatHsm.handleEvent(throwChargeRequestEvent);
	}

	public void requestUnChargeThrow()
	{
		combatHsm.handleEvent(throwUnChargeRequestEvent);
	}

	public void requestAim()
	{
		combatHsm.handleEvent(aimRrequest);
	}

	public void requestUnAim()
	{
		combatHsm.handleEvent(unAimRrequest);
	}

	public void reuestReleaseThrow()
	{
		combatHsm.handleEvent(throwReleaseRequestEvent);
	}

}
