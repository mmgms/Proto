
using Godot;
using HSM;
using MathUtils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

public partial class Main : Node3D
{

	[Export]
	public Node3D cameraYaw;

	[Export]
	public RichTextLabel debugLabel;
	
	[Export]
	public Label labelInteractionHint;
	[Export]
	public Label interactionDescription;
	[Export]
	public Label disguiseLabel;
	[Export]
	public Label disguiseStatusLabel;
	[Export]
	public Label areaInfoLabel;
	[Export]
	public Node3D ladderBlocksParent;

	[Export]
	public Node3D solidBlocksParent;

	[Export]
	public Node3D charactersParent;
	[Export]
	public Node3D charactersSpawnerParent;
	[Export]
	public Node3D doorSpawnerParent;

	[Export]
	public Node3D projectileParent;

	[Export]
	public Node3D spawnPositionParent;

	[Export]
	public Node3D ropeParent;

	[Export]
	public PackedScene projectileScene;
	[Export]
	public PackedScene ropeScene;
	[Export]
	public AudioStreamPlayer footStepsAudioPlayer;
	[Export]
	public AudioStreamPlayer aggroAudioPlayer;

	[Export]
	public AudioStream grassFootstep;
	[Export]
	public AudioStream woodFootstep;
	[Export]
	public AudioStream stoneFootstep;
	[Export]
	public AudioStream metalFootStep;

	[Export]
	public Godot.Collections.Array<Item> allItems;
	[Export]
	public Godot.Collections.Array<RoomObject> allRoomObjects;
	[Export]
	public InventoryUi inventoryUi;
	[Export]
	public Control lockedOnUi;

	[Export]
	public MeshInstance3D previewThrowMeshinstance;

	[Export]
	public PackedScene characterScene;

	[Export]
	public PackedScene characterModelScene;
	[Export]
	public PackedScene viewModelScene;
	[Export]
	public ProgressBar hpProgressBar;
	[Export]
	public PackedScene mossScene;
	[Export]
	public PackedScene aggroWaypointUiScene;
	[Export]
	public PackedScene doorScene;

	[Export]
	public PackedScene keyScene;
	
	[Export]
	public GridMap gridMap;

	public CharacterScene playerCharacterScene;

	private ViewModelScene viewModel;

	private FPSCameraController3D fPSCameraController3D;
	private PlayerController playerController;
	private float detectObstacleOffset = 0.7f;
	private float meleeRange = 1.2f;

	private float damageMelee = 50;
	private float damageProjectile = 10;

	private float projectileSpeed = 12;

	private int currentProjId = 0;
	private Dictionary<int, ProjectileScene> projectiles;

	private List<AiController> aiControllers;
	private List<CharacterScene> characters;
	private List<DoorScene> doorScenes;

	private List<MossScene> mossScenes;
	private List<RopeScene> ropeScenes;

	private World world;

	private AiController aiToDebug;
	private CharacterScene aiCharacterToDebug;

	private CompoundState interactionHsm;

	private CompoundState gameHsm;

	private AggroWaypointsManager aggroWaypointsManager;

	private ThrowActionPreview throwActionPreview;

	private float detectWaypointMaxRange = 10;

	private float regularCameraFov = 75;

	[Export]
	public MiniMapManager miniMapManager;

	private Random random;

	private float floorHeight = 3;
	public override void _Ready()
	{
		Engine.MaxFps = 60;

		Input.MouseMode = Input.MouseModeEnum.Captured;
		var seed = -284409592;
		seed = 924928453;
		// seed = System.Environment.TickCount;
		random = new Random(seed);
		GD.Print($"Seed: {seed}");

		buildItemScaleCache();
		iconRendererScene.setup(Definitions.UI.itemIconSize);

		miniMapManager.setup(() => playerCharacterScene.GlobalTransform, floorHeight);

		labelInteractionHint.Hide();

		characters = [];
		aiControllers = [];
		mossScenes = [];
		ropeScenes = [];
		projectiles = [];
		doorScenes = [];

		setupCamera();

		setupInteractionHsm();
		setupGameHsm();

		setupThrowActionPreview();
		getCamera().Fov = regularCameraFov;


	}

	[Export]
	public Mesh floorMesh;
	[Export]
	public Godot.Collections.Array<RoomTheme> roomThemes;

	[Export]
	public RoomTheme defaultTheme;
	public RoomTheme findRoomThemeByFileName(String name)
	{
		return roomThemes.FirstOrDefault((x) => GenericUtils.Files.getFileNameOfResource(x) == name, defaultTheme);
	}

	private MapGenerator3D.Map map;

	private async Task generateMapAndSpawnCharacters()
	{
		world = new World();
		//
		var levelGenerator = new LevelGenerator(findRoomThemeByFileName, (id, loc) => spawnItem(id, loc), 
			(transf) => spawnPlayer(transf.Translated(Vector3.Up)),
			(npcType, transf, idleMode, keyId) => spawnAiCharacter(npcType, characters.Count, transf, idleMode, keyId),
			(transf, size, keyId) => spawnDoor(transf, size, keyId, keyId != null),
			(tileType, pos, rotIdx) =>
			{
				miniMapManager.setTile(tileType, pos, rotIdx);
			},
			spawnRoomObject,
			getRoomObjectById);

		levelGenerator.updateMeshLibrary(roomThemes.ToList(), floorMesh, gridMap.MeshLibrary);
		await levelGenerator.generate(random, (int)floorHeight);

		map = levelGenerator.map;
		world.rooms = levelGenerator.map.rooms;

		foreach (var pos in levelGenerator.map.iterateMap())
		{
			var tile = levelGenerator.map.getTile(pos);
			var room = levelGenerator.map.getRoomPlacement(tile.roomId);
			if (room == null)
			{
				continue;
			}
			var roomType = room.Value.roomType;
			var tileType = Tile.Material.Wood;
			if (!string.IsNullOrEmpty(roomType.roomThemeName))
			{
				tileType = findRoomThemeByFileName(roomType.roomThemeName).floorTileMaterial;
			}
			var cell = new Vector3I(pos.X, pos.Z*(int)floorHeight-1, pos.Y);
			switch (tile.type)
			{
				case MapGenerator3D.Tile.Type.Ground:
					world.setTile(cell, new Tile { type = Tile.Type.Solid, material = tileType });
					break;
				case MapGenerator3D.Tile.Type.Wall:
					world.setTile(cell, new Tile { type = Tile.Type.Solid, material = tileType });
					foreach (var i in Enumerable.Range(0, (int)floorHeight))
					{
						world.setTile(cell + Vector3I.Up * i, new Tile { type = Tile.Type.Solid, material = Tile.Material.Stone });
					}
					break;
				case MapGenerator3D.Tile.Type.Door:
					world.setTile(cell, new Tile { type = Tile.Type.Solid, material = tileType });
					break;
			}
			world.setTile(cell, world.getTile(cell) with { roomId = tile.roomId });
		}

		levelGenerator.spawn(random, gridMap);
	}


	private void setupCamera()
	{
		this.fPSCameraController3D = new FPSCameraController3D(
					getCamera(),
					cameraYaw.GetChild(0) as Node3D, cameraYaw).SetMouseInputCallback();

		viewModel = viewModelScene.Instantiate() as ViewModelScene;
		getCamera().AddChild(viewModel);
		viewModel.setup(getItemScale);
	}


	private void setupAggroWaypointUiPerAiCharacters()
	{
		aggroWaypointsManager = new AggroWaypointsManager(getCamera(), aggroAudioPlayer, GetTree().CurrentScene, aggroWaypointUiScene,

					(id) => characters[id].GlobalPosition + Vector3.Up * 2.2f,
					() => playerCharacterScene.GlobalPosition,
					detectWaypointMaxRange);
		foreach (var aiController in aiControllers)
		{
			aggroWaypointsManager.addWaypointPerCharacterId(aiController.characterScene.id);
		}
	}


	private void setupThrowActionPreview()
	{
		throwActionPreview = new ThrowActionPreview(
			getCamera(),
			lockedOnUi,
			previewThrowMeshinstance,
			(from, to) =>
			{
				var res = PhysicsUtils.Queries.CheckStaticRaycastCollision3D(this.GetWorld3D().DirectSpaceState,

					Definitions.Layers.staticLayer, from, to);
				if (res == null)
				{
					return null;
				}
				return res.Position;
			},
			(id) => characters[id].hitBoxHead.GlobalPosition
			);
	}


	private void setupWorldFromCsg()
	{
		foreach (var child in ladderBlocksParent.GetChildren())
		{
			var ladderBlock = child as Node3D;
			var gridIdx = MathUtils.Functions.GetGridIdxFromPos(ladderBlock.GlobalPosition, Vector3.One);
			world.setTile(gridIdx, new Tile { isLadder = true, facingDirection = -ladderBlock.GlobalBasis.Z });
		}

		foreach (var child in solidBlocksParent.GetChildren())
		{
			if (!(child is CsgBox3D))
			{
				continue;
			}
			var csg = child as CsgBox3D;
			var material = Tile.Material.None;
			if (csg.Material.ResourcePath.Contains("wood"))
			{
				material = Tile.Material.Wood;
			}
			else if (csg.Material.ResourcePath.Contains("grass"))
			{
				material = Tile.Material.Grass;
			}

			else if (csg.Material.ResourcePath.Contains("metal"))
			{
				material = Tile.Material.Metal;
			}
			else if (csg.Material.ResourcePath.Contains("stone"))
			{
				material = Tile.Material.Stone;
			}


			foreach (int x in Enumerable.Range(0, (int)csg.Size.X))
			{
				foreach (int y in Enumerable.Range(0, (int)csg.Size.Y))
				{
					foreach (int z in Enumerable.Range(0, (int)csg.Size.Z))
					{


						var gridIdx = MathUtils.Functions.GetGridIdxFromPos(csg.GlobalPosition - csg.Size / 2 + new Vector3(x, y, z) + Vector3.One / 2, Vector3.One);
						var pos = MathUtils.Functions.GetCenteredPositionFromGridIdx(gridIdx, Vector3.One);
						//DebugDraw3D.DrawBox(pos, Quaternion.Identity, Vector3.One *1.1f, Colors.Red, true, 10);
						//GD.Print(pos);




						world.setTile(gridIdx, new Tile { type = Tile.Type.Solid, material = material });
					}
				}
			}
		}
	}


	private void setupDoorsFromSpawners()
	{
		foreach (var child in doorSpawnerParent.GetChildren())
		{
			var node = child as DoorScene;
			child.QueueFree();
			var isLocked = node.editorIsLocked;
			spawnDoor(node.Transform, new Vector3(), node.editorIsLocked ? node.editorKeyId : null, isLocked);
		}
	}


	private void setupCharactersFromSpawners()
	{
		var currentIdx = 0;
		foreach (var child in charactersSpawnerParent.GetChildren())
		{
			var spawner = child as CharacterSpawnerScene;
			if (spawner.Visible == false)
			{
				continue;
			}
			if (spawner.isPlayer)
			{
				spawnPlayer(spawner.Transform);
				currentIdx += 1;
				continue;
			}
			spawnAiCharacter(spawner, currentIdx, spawner.hasKey ? spawner.keyId : null);
			currentIdx += 1;
		}
	}

	private void spawnAiCharacter(CharacterSpawnerScene characterSpawnerScene, int id, Definitions.KeyId? keyId)
	{
		spawnAiCharacter(Definitions.NpcType.Guard, id, characterSpawnerScene.Transform, characterSpawnerScene.idleMode, keyId);
	}

	private void spawnAiCharacter(Definitions.NpcType npcType, int id, Transform3D transform3D, AiController.IdleMode idleMode, Definitions.KeyId? keyId)
	{
		var transform = transform3D;
		var character = spawnCharacter(id, transform, false, npcType);

		characters.Add(character);

		character.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.Thrower), 0);
		character.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.Arrow), 1, 100);
		character.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.Knife), 2);

		if (keyId != null)
		{
			character.addKey(keyId.Value);
		}

		var aiController = new AiController(character, AiController.AggroMode.Ranged, idleMode,
			isTargetEnemy, (from, to) => getPath(from, to, true), getTargetingPosition, checkCanShoot, isTileWalkable,
			getTileDoorInfo, openDoorOnTile,
			null,
			(ch) =>
			{
				return ch == playerCharacterScene;
			},
			isCharacterInTrespassingArea
			);
		aiControllers.Add(aiController);

		aiToDebug = aiController;
		aiCharacterToDebug = character;
		aiController.OnBodyWokenUp += () =>
		{
			var info = bodySituationsInfo.FirstOrDefault((x) => x.characterHandling == character.id);	
			if (info != null)
			{
				bodySituationsInfo.Remove(info);
			}
		};

		aiController.OnRangedAggro = (enabled) =>
		{
			CharacterModel characterModel = character.characterModel;
			if (enabled)
			{
				characterModel.aimWeapon();
			}
			else
			{
				characterModel.unAimWeapon();
			}	
		};

		aiController.OnPercVisibleTargetChanged += (x, perc) =>
		{
			if (x == playerCharacterScene.id)
			{
				
				aggroWaypointsManager.setWaypointPercentage(id, perc);
			}
		};
		//character.addDisguiseCompromised(CharacterScene.DisguiseType.Civilian);
	}

	private bool isTargetEnemy(CharacterScene me, CharacterScene who)
	{
		var aiController = getAiController(me.id); 
		if (aiController.alliedCharacter != null)
		{
			return aiController.alliedCharacter != who;
		}

		if (who != playerCharacterScene)
		{
			return false;
		}

		if (who.disguiseWearing != null)
		{
			if (me.isDisguiseCompromised(who.disguiseWearing.Value))
			{
				return true;
			}

			if (isCharacterInHostileArea(who))
			{
				return true;

			}
			return false;
		}

		return true;
	}

	private bool isCharacterInHostileArea(CharacterScene who)
	{
		var standingTile = world.getTile(getGridIdxPerCharacter(who) + Vector3I.Down);
		if (standingTile.roomId != -1)
		{
			return map.isRoomHostile(standingTile.roomId, who.disguiseWearing.Value);
		}

		return false;
	}

	private bool isCharacterInTrespassingArea(CharacterScene who)
	{
		var standingTile = world.getTile(getGridIdxPerCharacter(who) + Vector3I.Down);
		if (standingTile.roomId != -1)
		{
			return map.isRoomTrespassing(standingTile.roomId, who.disguiseWearing.Value);
		}

		return false;
	}


	private Vector3I getGridIdxPerCharacter(CharacterScene characterScene)
	{
		return Functions.GetGridIdxFromPos(characterScene.GlobalPosition, Vector3.One);
	}

	public RoomObject getRoomObjectById(RoomObjectId id)
	{
		return allRoomObjects.First((x) => x.id == id);
	}

	private void spawnPlayer(Transform3D transform)
	{
		playerCharacterScene = spawnCharacter(0, transform, true);

		playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.AllyBrick), 0);
		playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.Knife), 1, 3);
		playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.SpeedPills), 2, 3);
		// playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.FireCracker), 2, 3);
		// playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.Granade), 3, 30);
		// playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.ProximityMine), 4, 30);
		playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.Thrower), 4);
		playerCharacterScene.addItem(allItems.FirstOrDefault((x) => x.id == ItemId.GrapplingHook), 5);

		playerController = new PlayerController(playerCharacterScene, cameraYaw);

		characters.Add(playerCharacterScene);

		inventoryUi.setup(playerCharacterScene.inventory, 
			() => [playerCharacterScene.currentSelectedGunSlot, 
				playerCharacterScene.currentSelectedItemSlot],
			getItemTexture);
		playerCharacterScene.OnInventorySlotChaged += () => inventoryUi.update();

		playerCharacterScene.hp.OnChanged += (val) => updateHpProgressBar(playerCharacterScene.hp);
		updateHpProgressBar(playerCharacterScene.hp);

		playerCharacterScene.OnDisguiseChanged += () => {
			updateDisguiseLabel();
			updateDisguiseStatusLabel();
		};
		updateDisguiseLabel();

		playerMoneyAmount = new GenericUtils.Stat(13, 0, float.PositiveInfinity); 
		updateMoneyLabel();
		playerMoneyAmount.OnChanged += (x) => updateMoneyLabel();

		playerCharacterScene.OnEquipItem += (i, d) =>
		{
			_ = viewModel.equipItem(i, d);	
		};
		playerCharacterScene.OnAim += (g) => viewModel.aim();
		playerCharacterScene.OnUnAim += viewModel.unAim;
		playerCharacterScene.OnChargingThrow += viewModel.chargeThrow;
		playerCharacterScene.OnUnChargeThrow += viewModel.unChargeThrow;
		playerCharacterScene.OnThrowReleased += viewModel.releaseThrow;
		playerCharacterScene.OnUsingItem += viewModel.use;
		playerCharacterScene.OnShooting += viewModel.shoot;
		playerCharacterScene.OnReloading += viewModel.reload;

	}

	private void updateDisguiseLabel()
	{
		disguiseLabel.Text = playerCharacterScene.disguiseWearing.ToString();
	}

	private void updateMoneyLabel()
	{
		moneyAmountLabel.Text = $"{playerMoneyAmount.value:0.00}$";
	}


	private Event interactableFocusedEvent = new Event("InteractableFocused");
	private Event interactableLostFocusEvent = new Event("InteractableLostFocus");
	private Event interactionConfirm = new Event("InteractionConfirm");

	private Interactable3D lastInteractable;
	private void setupInteractionHsm()
	{
		var noInteractableFocused = new AtomicState("NoInteractable", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				collectInteractable();
				if (lastInteractable != null)
				{
					interactionHsm.handleEvent(interactableFocusedEvent);
				}
			}
		});
		var interactableFocused = new AtomicState("Interactable Focused", new StateCallbacks
		{
			onEnterAction = () =>
			{
				labelInteractionHint.Show();
			},
			onExitAction = () =>
			{
				labelInteractionHint.Hide();
				interactionDescription.Text = "";
			},
			onProcessAction = (delta) =>
			{
				collectInteractable();
				if (lastInteractable == null)
				{
					interactionHsm.handleEvent(interactableLostFocusEvent);
					return;
				}
				if (lastInteractable.getActionDescription != null)
				{
					var canInteract = lastInteractable.CanInteract(null);
					interactionDescription.Text = lastInteractable.getActionDescription(canInteract);
					GenericUtils.NodeUtilities.SetLabelOverrideColor(interactionDescription, canInteract ? Colors.Green: Colors.Red);
				}
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(interactionConfirm))
				{
					if (lastInteractable.CanInteract(null))
					{
						lastInteractable.Interact(null);
					}
				}
			}
		});

		interactionHsm = new CompoundState("Interactions", [noInteractableFocused, interactableFocused])
			.addTransition(noInteractableFocused.getId(), interactableFocused.getId(), interactableFocusedEvent)
			.addTransition(interactableFocused.getId(), noInteractableFocused.getId(), interactableLostFocusEvent);
	}

	private Event gameOverEvent = new Event("GameOver");
	private Event mapGeneratedEvent = new Event("MapGenerated");
	private Event seeThroughRequest = new Event("SeeThroughRequest");

	private InputEvent latestInputEvent;
	private Event unhandledInputEvent = new Event("UnhandledInput");
	private Event mapToggleRequestEvent = new Event("MapToggleRequest");

	private void setupGameHsm()
	{

		var seeNormal = new AtomicState("SeeNormal");
		var seeThrough = new AtomicState("SeeThrough", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				foreach (var character in characters)
				{
					if (character == playerCharacterScene)
					{
						continue;
					}
					character.characterModel.setSeeThrough(character.Position.DistanceTo(playerCharacterScene.Position) < seeThroughRange);
				}
			},
			onExitAction = () =>
			{
				foreach (var character in characters)
				{
					if (character == playerCharacterScene)
					{
						continue;
					}
					character.characterModel.setSeeThrough(false);
				}
			}
		});

		var xRayVisionHsm = new CompoundState("SeeMode", [seeNormal, seeThrough])
			.addTransition(seeNormal.getId(), seeThrough.getId(), seeThroughRequest)
			.addTransition(seeThrough.getId(), seeNormal.getId(), seeThroughRequest);

		var generatingMapState = new AtomicState("GeneratingMap", new StateCallbacks()
		{
			onEnterAction = async () => 
			{
				await buildItemIconCache();
				await generateMapAndSpawnCharacters();
				setupAggroWaypointUiPerAiCharacters();
				gameHsm.handleEvent(mapGeneratedEvent);
			}
		});

		var inGame = new AtomicState("InGame", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				processPlayerInput(delta);

				cameraFollowPlayer();

				var (pos, dir) = viewModel.getThrowPositionDirection();
				playerCharacterScene.setThrowPositionDirection(pos, dir);

				playFootsteps(delta);

				aggroWaypointsManager.process();
				throwActionPreview.show(
					playerCharacterScene.getThrowPosition(), 
					playerCharacterScene.getThrowDirection() * throwVelocity);
				
				throwActionPreview.setLockedOn(playerCharacterScene.characterLockedOn != null 
					? playerCharacterScene.characterLockedOn.id : -1);

				if (playerCharacterScene.isDead)
				{
					gameHsm.handleEvent(gameOverEvent);
				}

				updateAreaInfoLabel();

				miniMapManager.updatePlayerPosition(delta);
				miniMapManager.moveCameraToPlayer();
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(unhandledInputEvent))
				{
					fPSCameraController3D.handleInput(latestInputEvent);
					playerController.handleInput(latestInputEvent);
				}
			}
		});

		var inMap = new AtomicState("InMap", new StateCallbacks
		{
			onProcessAction = (delta) =>
			{
				var direction = Input.GetVector("left", "right", "forward", "back");
				// miniMapManager.updatePlayerPosition(delta);
				miniMapManager.moveCamera(direction);
			}, 
			onEnterAction = () =>
			{
				miniMapManager.setFullScreen(true);
			},
			onExitAction = () =>
			{
				miniMapManager.setFullScreen(false);
			},
			onHandleEventAction = (e) =>
			{
				if (e.Equals(unhandledInputEvent))
				{
					if (latestInputEvent.IsActionPressed("map_up"))
					{
						miniMapManager.moveFloor(1);
					}
					if (latestInputEvent.IsActionPressed("map_down"))
					{
						miniMapManager.moveFloor(-1);
					}
				}
			}
		});

		var playerInputManagement = new CompoundState("Playing", [inGame, inMap], new StateCallbacks
		{
	
		})
		.addTransition(inGame.getId(), inMap.getId(), mapToggleRequestEvent)
		.addTransition(inMap.getId(), inGame.getId(), mapToggleRequestEvent);

		var playingState = new ParallelState("Playing", [playerInputManagement, xRayVisionHsm], new StateCallbacks
		{
	
		});

		var gameOver = new AtomicState("GameOver", new StateCallbacks
		{
			onEnterAction = () =>
			{
				
			},
			onProcessAction = (delta) =>
			{
				cameraFollowPlayer();
			}
		});

		var mapGeneratedState = new CompoundState("MapGenerated", [playingState, gameOver], new StateCallbacks
			{
				onProcessAction = (delta) =>
				{
					aiControllers.ForEach((x) => x.process(delta));
					characters.ForEach((x) => x.process(delta));
					characterModels.ForEach((x) => x.process(delta));
					doorScenes.ForEach((x) => x.process(delta));
					illegalItemDetectorScenes.ForEach((x) => x.process(delta));
					processObjects(delta);
					processDebug();
					processBodies();

				}
			})
			.addTransition(playingState.getId(), gameOver.getId(), gameOverEvent);

		gameHsm = new CompoundState("Game", [generatingMapState, mapGeneratedState])
			.addTransition(generatingMapState.getId(), mapGeneratedState.getId(), mapGeneratedEvent);

		gameHsm.enterInitial();
	}

	
	private void processBodies()
	{
		foreach (var info in bodySituationsInfo)
		{
			if (info.characterHandling != -1)
			{
				continue;
			}
			var body = characters[info.characterId];
			var controllerToAlert = aiControllers
				.Where((x) => x.characterScene != body && !x.characterScene.isDead && !x.characterScene.isUnconcious)
				.Where((x) => x.checkCanSeeCharacter(body))
				.MinBy((x) => x.characterScene.GlobalPosition.DistanceTo(body.GlobalPosition));

			if (controllerToAlert == null)
			{
				continue;
			}
			controllerToAlert.alertBody(body);
			info.characterHandling = controllerToAlert.characterScene.id;
		}
	}

	
	private float maxInteractDistance = 1.5f;

	private void collectInteractable()
	{
		var area = PhysicsUtils.Queries.CheckAreaRaycastAvoidStatic3D(GetWorld3D().DirectSpaceState, Definitions.Layers.staticLayer, Definitions.Layers.interactableLayer, 
			playerCharacterScene.getHeadPositionFirstPerson(), playerCharacterScene.getHeadPositionFirstPerson() + playerCharacterScene.lastDesiredAimDirection * maxInteractDistance);
		if (area != null)
		{
			lastInteractable = area as Interactable3D;
			if (!lastInteractable.IsEnabled())
			{
				lastInteractable = null;
			}
		}
		else
		{
			lastInteractable = null;
		}
	}

	private void updateHpProgressBar(GenericUtils.Stat hp)
	{
		hpProgressBar.Value = hp.value/hp.maxValue * 100;
	}

	public class BodySituationInfo
	{
		public int characterId;
		public int characterHandling = -1;
		public BodySituationInfo(){}
	}

	private Dictionary<CharacterScene.DisguiseType, List<int>> charactersCompromisingDisguises = [];
	private List<BodySituationInfo> bodySituationsInfo = [];

	private void addBodyFoundInfo(int bodyId)
	{
		bodySituationsInfo.Add( new BodySituationInfo {characterId = bodyId});
	}

	private void removeCharacterHandlingBody(int characterId)
	{

		var info = bodySituationsInfo.FirstOrDefault((x) => x.characterHandling == characterId);
		if (info == null)
		{
			return;
		}
		info.characterHandling = -1;

	}

	private float zoomedInCameraFov = 40;

	private List<CharacterModel> characterModels = [];

	public CharacterScene spawnCharacter(int id, Transform3D transform, bool isPlayer, Definitions.NpcType? npcType=null)
	{
		var instance = characterScene.Instantiate() as CharacterScene;
		charactersParent.AddChild(instance);
		var characterModelInstance = isPlayer ? null : characterModelScene.Instantiate() as CharacterModel;

		if(characterModelInstance != null)
		{
			characterModelInstance.RotateY(Mathf.Pi);
			characterModels.Add(characterModelInstance);
			characterModelInstance.setup(() => instance.getCurrentVelocity().Length() > 0);

			instance.OnEquipItem += (item, dur) =>
			{
				if (item.isGun && item.packedScene != null)
				{
					characterModelInstance.equipWeapon(item.packedScene, getItemScale(item.packedScene.ResourcePath));
				}
			};
		}

		instance.setup(
			id,
			isPlayer ? CharacterScene.DisguiseType.Civilian : CharacterScene.DisguiseType.Guard,
			transform,
			characterModelInstance,
			isPlayer ? CharacterScene.MovementMode.Player : CharacterScene.MovementMode.Npc,
			enableHeadHitbox: (isPlayer || npcType.Value == Definitions.NpcType.ShopKeeper) ? false : true,
			() => getClimbInfo(instance), 
			() => getIsInLadderTile(instance.Position), 
			isFacingObstacle, getDirectionIntoLadder, 
			(g, i, p, d) => shootProjectile(instance, g, i, p, d),
			(i, p, d, ch) => throwProjectile(instance, i, p, d, ch),
			useItemAction: (i) => useItem(instance, i),
			(i, p, d) => performMeleeAttack(instance, i, p, d),
			getCharacterThrowLockon
			);

		instance.OnDead += () =>
		{
			instance.interactable3D.SetEnabled(true);
			foreach (var (x, characterIds) in charactersCompromisingDisguises)
			{
				characterIds.Remove(instance.id);
			}
			updateDisguiseStatusLabel();
			addBodyFoundInfo(instance.id);

			removeCharacterHandlingBody(instance.id);
			aggroWaypointsManager.resetWaypointPerCharacter(instance.id);

			if (!isPlayer)
			{
				dropKeys(instance);
			}
		};
		instance.OnUnconcious += () =>
		{
			instance.interactable3D.SetEnabled(true);
			addBodyFoundInfo(instance.id);
	
			removeCharacterHandlingBody(instance.id);
			aggroWaypointsManager.resetWaypointPerCharacter(instance.id);

			if (!isPlayer)
			{
				dropKeys(instance);
			}
		};

		instance.interactable3D.getActionDescription = (available) =>
		{
			if (available)
			{
				return $"Take Disguise ({instance.disguiseWearing.Value})";;	
			}
			return "Already Wearing Disguise";
		};
		instance.interactable3D.canInteract = (x) =>
		{
			return instance.disguiseWearing != null && instance.disguiseWearing.Value != playerCharacterScene.disguiseWearing.Value;
		};
		instance.interactable3D.onInteraction = (x) =>
		{
			if (instance.disguiseWearing == null)
			{
				return;
			}
			if (playerCharacterScene.disguiseWearing != null)
			{
				spawnDisguise(playerCharacterScene.Position, playerCharacterScene.disguiseWearing.Value);
			}
			playerCharacterScene.setDisguise(instance.disguiseWearing); 

			instance.setDisguise(null);
		};

		instance.OnDisguiseCompromisedAdded += (disguise) =>
		{
			if (!charactersCompromisingDisguises.TryGetValue(disguise, out List<int> val))
			{
				charactersCompromisingDisguises.Add(disguise, [instance.id]);
				updateDisguiseStatusLabel();
				return;
			}
			val.Add(instance.id);
			updateDisguiseStatusLabel();
		};

		instance.OnChargingThrow += () =>
		{
			throwActionPreview.setEnabled(true);
		};

		instance.OnUnChargeThrow += () =>
		{
			throwActionPreview.setEnabled(false);
		};

		if (isPlayer)
		{	
			instance.OnAim += (item) =>
			{
				getCamera().Fov = zoomedInCameraFov;
			};

			instance.OnUnAim += () =>
			{
				getCamera().Fov = regularCameraFov;
			};
		}
		
		return instance;
	}

	private void dropKeys(CharacterScene instance)
	{
		foreach (var id in instance.keys)
		{
			spawnKey(instance.Position + MathUtils.Functions.RandomDirectionXZ() * 0.5f + Vector3.Up, id);
		}
	}

	private List<KeyScene> keyScenes = [];
	public void spawnKey(Vector3 posiiton, Definitions.KeyId id)
	{
		var instance = keyScene.Instantiate() as KeyScene;
		GetTree().CurrentScene.AddChild(instance);
		instance.setup(posiiton, id);
		instance.interactable3D.getActionDescription = (enabled) =>
		{
			return $"Pick up {instance.keyId} key";
		};
		instance.interactable3D.canInteract = (x) => true;
		instance.interactable3D.onInteraction = (x) => {
			playerCharacterScene.addKey(instance.keyId);
			instance.QueueFree();
		};
		keyScenes.Add(instance);
	}
	private DoorScene doorSceneToDebug;
	public void spawnDoor(Transform3D transform3D, Vector3 size, Definitions.KeyId? keyId, bool startLocked=false)
	{
		var instance = doorScene.Instantiate() as DoorScene;
		GetTree().CurrentScene.AddChild(instance);
		doorSceneToDebug = instance;
		instance.setup(transform3D, size, keyId, startLocked);
		instance.interactable3D.getActionDescription = (enabled) =>
		{
			if (instance.isLocked)
			{
				if (!enabled)
				{
					return $"Missing {instance.keyId} Key";
				}
				return $"Unlock With {instance.keyId} Key ";
			}
			if (instance.isClosed)
			{
				return "Open";
			}
			return "Close";	
		};
		instance.interactable3D.canInteract = (x) =>
		{
			return instance.isOpen || 
				(instance.isClosed && !instance.isLocked ) || 
				(instance.isLocked && instance.keyId != null && playerCharacterScene.hasKey(instance.keyId.Value));
		};
		instance.interactable3D.onInteraction = (x) =>
		{
			if (instance.isLocked)
			{
				instance.requestUnlock();
				return;
			}
			if (instance.isClosed)
			{
				instance.requestOpen();
				return;
			}
			if (instance.isOpen)
			{
				instance.requestClose();
				return;
			}
		};
		doorScenes.Add(instance);
		var gridIdx = MathUtils.Functions.GetGridIdxFromPos(transform3D.Origin + Vector3.Up * 0.5f, Vector3.One);
		world.setTile(gridIdx, world.getTile(gridIdx) with {doorId = doorScenes.Count-1});
	}

	public void spawnRoomObject(RoomObjectId id, Transform3D transform, Vector3I size)
	{
		if (id == RoomObjectId.MetalDetector)
		{
			spawnIllegalItemDetector(transform);
			return;
		}
		if (id == RoomObjectId.Loot)
		{
			spawnLoot(transform);
			return;
		}

		if (id == RoomObjectId.ShopCounter)
		{
			var obj = getRoomObjectById(id);
			var obstaclesHeight=1.1f;
			spawnObstacle(transform, obj.size, obj.material, obstaclesHeight);
			var from = transform.Translated(Vector3.Up * obstaclesHeight).Origin;
			var to = from + transform.Basis.X * (obj.size.X-1);
			spawnItemsOnCounter(4, from, to);
			return;
		}

		if (id == RoomObjectId.Obstacle)
		{
			spawnObstacle(transform, new Vector2I(size.X, size.Y), allRoomObjects.First((x) => x.id == RoomObjectId.Obstacle).material, size.Z);
			return;
		}
		
		if (id == RoomObjectId.Stairs)
		{
			spawnStairs(transform.TranslatedLocal((Vector3.Left + Vector3.Forward)/2), size, allRoomObjects.First((x) => x.id == RoomObjectId.Stairs).material);
			return;
		}
	}

	public void spawnStairs(Transform3D transform, Vector3I size, Material material)
	{
		var parent = new Node3D();
		GetTree().CurrentScene.AddChild(parent);

		var meshInstance = new MeshInstance3D();
		// var mesh = new BoxMesh();
		// mesh.Size = new Vector3(size.X, size.Z, size.Y);
		ArrayMesh mesh = GenericUtils.MeshGeneration.generateRamp(size);
		parent.Transform = transform;

		parent.AddChild(meshInstance);
		// meshInstance.Position = new Vector3(size.X, size.Z, size.Y)/2;
		meshInstance.Mesh = mesh;
		meshInstance.MaterialOverride = material;
		meshInstance.CreateConvexCollision();

		foreach (var x in Enumerable.Range(0, size.X+1))
		{
			foreach (var y in Enumerable.Range(0, size.Y))
			{
				
				var cell = Functions.GetGridIdxFromPos(transform.Origin + (transform.Basis.X+transform.Basis.Z)/2 + Vector3.Up/2
					+ transform.Basis.X * x
					+ transform.Basis.Y * x + transform.Basis.Z * y, Vector3.One);
				if (x == 0 && y == 0)
				{
					miniMapManager.setStairs(new Vector3I(cell.X, cell.Z, (int)Math.Floor(cell.Y/floorHeight)), 1);
				}
				if (x == size.X)
				{
					
					world.setTile(cell, world.getTile(cell) with {type = Tile.Type.Free, isTopOfRamp=true, facingDirection = -transform.Basis.X });
				}
				else
				{
					world.setTile(cell, world.getTile(cell) with {type = Tile.Type.Free, isRamp=true, facingDirection = -transform.Basis.X });
				}

				// DebugDraw3D.DrawSphere(Functions.GetCenteredPositionFromGridIdx(cell, Vector3.One), 0.5f, null, 1000);
			}

		}

	}


	public void spawnObstacle(Transform3D transform, Vector2I size, Material material, float obstaclesHeight)
	{
		var parent = new Node3D();
		parent.Transform = transform;

		var staticBody = new StaticBody3D();
		var collision = new CollisionShape3D();
		var shape = new BoxShape3D();
		shape.Size = new Vector3(size.X, obstaclesHeight, size.Y );
		collision.Shape = shape;
		parent.AddChild(staticBody);
		staticBody.AddChild(collision);
		collision.Shape = shape;

		var meshInstance = new MeshInstance3D();
		var mesh = new BoxMesh();
		mesh.Size = new Vector3(size.X, obstaclesHeight, size.Y );
		meshInstance.Mesh = mesh;
		meshInstance.MaterialOverride = material;
		parent.AddChild(meshInstance);

		var offset = new Vector3{Y = obstaclesHeight/2, X = (float)(size.X-1)/2, Z = (float)(size.Y-1)/2};
		staticBody.Position = offset;
		meshInstance.Position = offset;

		GetTree().CurrentScene.AddChild(parent);

		foreach (var pos in Functions.enumerateSize(Vector2I.Zero, size))
		{
			foreach (var z in Enumerable.Range(0, (int)obstaclesHeight))
			{	
				var cell = Functions.GetGridIdxFromPos(transform.Origin + Vector3.Up/2
					+ transform.Basis.X * pos.X
					+ transform.Basis.Z * pos.Y + transform.Basis.Y * z, Vector3.One);
				world.setTile(cell, world.getTile(cell) with {type = Tile.Type.Solid});
			}
		}
	}

	public void spawnItemsOnCounter(int num, Vector3 fromPos, Vector3 toPos)
	{
		var itemList = allItems.Where((x) => x.packedScene != null).ToList();
		GenericUtils.ListUtils.Shuffle(random, itemList);

		foreach (var i in Enumerable.Range(0, num))
		{
			spawnItem(itemList[i].id, fromPos + (float)i/(num-1) * (toPos - fromPos), true);
		}

	}


	[Export]
	public PackedScene illegalItemDetectorScene;
	public List<IllegalItemDetectorScene> illegalItemDetectorScenes = [];
	private void spawnIllegalItemDetector(Transform3D transform)
	{
		var instance = illegalItemDetectorScene.Instantiate() as IllegalItemDetectorScene;
		GetTree().CurrentScene.AddChild(instance);
		instance.setup(transform, 
			() => getGridIdxPerCharacter(playerCharacterScene),
			() => playerCharacterScene.inventory.getSlotIndices((x) => x.item.isIllegal).Any(),
			() => alertIllegalAction(playerCharacterScene, false));
		illegalItemDetectorScenes.Add(instance);
		var obstaclePos = Functions.GetGridIdxFromPos(transform.Origin + Vector3.Up/2 + transform.Basis.X, Vector3.One);
		foreach (var i in Enumerable.Range(0, 3))
		{
			var p = obstaclePos + i * Vector3I.Up;
			DebugDraw3D.DrawSphere(Functions.GetCenteredPositionFromGridIdx(p, Vector3.One), 0.5f, Colors.RebeccaPurple, 10);
			world.setTile(p, world.getTile(p) with {type = Tile.Type.Solid, isObstacle = true});
		}

	}
	[Export]
	public PackedScene lootScene;
	[Export]
	public Label moneyAmountLabel;
	private float lootMoneyValue = 10;
	private GenericUtils.Stat playerMoneyAmount;
	public void spawnLoot(Transform3D transform)
	{
		var instance = lootScene.Instantiate() as LootScene;
		GetTree().CurrentScene.AddChild(instance);
		instance.setup(transform.Origin, lootMoneyValue);
		instance.interactable3D.getActionDescription = (enabled) =>
		{
			if (enabled)
			{
				return $"Pick Up Loot ({lootMoneyValue}$)";
			}
			return "";
		};
		instance.interactable3D.canInteract = (x) =>
		{
			return true;
		};
		instance.interactable3D.onInteraction = (x) =>
		{
			playerMoneyAmount.increase(instance.moneyValue);
			instance.QueueFree();
		};

	}	

	private CharacterScene getCharacterThrowLockon(Vector3 from, Vector3 direction, float maxRange)
	{
		var res = PhysicsUtils.Queries.CheckAreaRaycastAvoidStatic3D(GetWorld3D().DirectSpaceState, 
			Definitions.Layers.staticLayer, 
			Definitions.Layers.hitboxLayer,
			from, from + direction * maxRange, false, [playerCharacterScene.hitBoxBody, playerCharacterScene.hitBoxHead]);
		

		if (res != null)
		{
			var character = (res as HitBox3D).GetParent() as CharacterScene;
			var characterHitboxHead = character.hitBoxHead;
			if (characterHitboxHead == res)
			{
				return character;
			}
		}

		return null;
	}

	private void updateDisguiseStatusLabel()
	{
		if (!charactersCompromisingDisguises.TryGetValue(playerCharacterScene.disguiseWearing.Value, out List<int> val))
		{
			disguiseStatusLabel.Text = "";
			return;
		}
		if (val.Count == 0)
		{
			disguiseStatusLabel.Text = "";
			return;
		}
		disguiseStatusLabel.Text = "Compromised";
		return;
	}

	public Vector3 getDirectionIntoLadder(Vector3 positionInLadderTile)
	{
		var gridIdx = MathUtils.Functions.GetGridIdxFromPos(positionInLadderTile, Vector3.One);
		return  -world.getTile(gridIdx).facingDirection;
	}

	public bool getIsInLadderTile(Vector3 position)
	{
		var gridIdx = MathUtils.Functions.GetGridIdxFromPos(position, Vector3.One);
		return world.getTile(gridIdx).isLadder;
	}

	public bool isTileWalkable(Vector3I idx)
	{	
		var tile = world.getTile(idx);
		if(tile.type == Tile.Type.Solid || tile.isObstacle)
		{
			return false;
		}
		if (tile.doorId != -1)
		{
			if (doorScenes[tile.doorId].isClosed)
			{
				return false;
			}
			
		}

		var bottomTile = world.getTile(idx+Vector3I.Down);
		if (bottomTile.type != Tile.Type.Solid)
		{
			return false;
		}
		return true;
	}

	public AiController.TileDoorInfo? getTileDoorInfo(Vector3I idx)
	{	
		var tile = world.getTile(idx);
		if(tile.doorId == -1)
		{
			return null;
		}
		return new AiController.TileDoorInfo{isOpen = doorScenes[tile.doorId].isOpen};
	}

	public void openDoorOnTile(Vector3I idx)
	{
		doorScenes[world.getTile(idx).doorId].requestOpen();
	}

	public Vector3 getFloorSnappedPositionFromGridIdx(Vector3I idx)
	{
		return MathUtils.Functions.GetCenteredPositionFromGridIdx(idx, Vector3.One) - Vector3.Up/2;
	}

	public CharacterScene.ClimbInfo getClimbInfo(CharacterScene characterScene)
	{
		var info = new CharacterScene.ClimbInfo();
		var direction = characterScene.getHeading();
		var headPosition = characterScene.getHeadPositionFirstPerson();
		var targetPosition = headPosition+direction*detectObstacleOffset;

		var res = PhysicsUtils.Queries.CheckStaticRaycastCollision3D(this.GetWorld3D().DirectSpaceState, 0b1, headPosition, targetPosition);
		if (res == null)
		{
			info.canClimb = false;
			return info;
		}
		info.canClimb = true;
		var gridIdx = MathUtils.Functions.GetGridIdxFromPos(targetPosition, Vector3.One);
		var emptyIdx = gridIdx + Vector3I.Up;
		if(world.getTile(emptyIdx).type != Tile.Type.Free)
		{
			info.canClimb = false;
		}
		info.endPostition = MathUtils.Functions.GetCenteredPositionFromGridIdx(emptyIdx, Vector3.One)+Vector3.Down * 0.5f;

		return info;
	}

	public bool isFacingObstacle(Vector3 from, Vector3 direction)
	{
		var res = PhysicsUtils.Queries.CheckStaticRaycastCollision3D(this.GetWorld3D().DirectSpaceState, 0b1, from, from + direction * detectObstacleOffset);
		return res != null;
	}

	public void performMeleeAttack(CharacterScene character, Item item, Vector3 position, Vector3 direction)
	{
		var area = PhysicsUtils.Queries.CheckAreaRaycastAvoidStatic3D(character.GetWorld3D().DirectSpaceState, Definitions.Layers.staticLayer, Definitions.Layers.hitboxLayer,
			position, position + direction * meleeRange);
		DebugDraw3D.DrawLine(position, position + direction * meleeRange, Godot.Colors.Red, 0.1f);
		if (area == null)
		{
			return;
		}

		(area as HitBox3D).Hit( new Definitions.DamageInfo{damage = damageMelee, isLethal=true});
	}

	private float throwVelocity = 5;
	private float throwFastVelocity = 25;
	public void throwProjectile(CharacterScene character, CharacterScene.ItemSlot slot, Vector3 position, Vector3 direction, CharacterScene lockedOnCharacter)
	{
		var instance = projectileScene.Instantiate() as ProjectileScene;

		projectileParent.AddChild(instance);

		var finalVelocity = throwVelocity * direction;
		if (lockedOnCharacter != null)
		{
			finalVelocity = position.DirectionTo(lockedOnCharacter.hitBoxHead.GlobalPosition) * throwFastVelocity;
		}

		setupProjectile(instance, character, slot.item, position, finalVelocity, lockedOnCharacter, slot.itemSceneControlledId);

		alertIllegalAction(character);
	}

	private float shootVelocity = 35;

	public void shootProjectile(CharacterScene character, Gun gun, CharacterScene.ItemSlot slot, Vector3 position, Vector3 direction)
	{
		var instance = projectileScene.Instantiate() as ProjectileScene;

		projectileParent.AddChild(instance);

		var finalVelocity = shootVelocity * direction;

		setupProjectile(instance, character, slot.item, position, finalVelocity, null, slot.itemSceneControlledId);

		alertIllegalAction(character);
	}

	// public float illegalActionRange = 5;
	public void alertIllegalAction(CharacterScene who, bool checkVisible=true, float range=10)
	{
		if (who != playerCharacterScene)
		{
			return;
		}
		var charactersInvolved = collectCharactersInRange(who.GlobalPosition, range).Where((x) => x != playerCharacterScene);
		foreach (var character in charactersInvolved)
		{
			getAiController(character.id).alertIllegalAction(who, checkVisible);
		}
	}

	private float hpIncreaseHpPills = 20;

	public void useItem(CharacterScene character, CharacterScene.ItemSlot slot)
	{
		switch (slot.item.id)
		{
			case ItemId.RemoteMineController:
				var projectileScene = projectiles[slot.itemSceneControlledId];
				alertNoise(projectileScene.GlobalPosition, granadeNoiseRange);
				explode(projectileScene.GlobalPosition, granadeExplosionRange);
				projectileScene.destroyed = true;
				break;
			case ItemId.HealthPills:
				character.hp.increase(hpIncreaseHpPills);
				break;
			case ItemId.SpeedPills:
				character.speed.increaseTemporary(1.5f, 10);
				break;
			default:
				break;
		}
	}

	public float knifeNoiseRange = 4;
	public float granadeNoiseRange = 10;
	public float brickNoiseRange = 4;
	public float fireCrackerNoiseRange = 6;

	public float granadeExplosionRange = 4;

	public float proximityMineRange = 2;

	[Export]
	public PackedScene itemZoo;
	[Export]
	public IconRendererScene iconRendererScene;

	private Dictionary<String, Vector3> itemScaleCache = [];

	private Dictionary<ItemId, Texture2D> itemIconCache = [];

	private void buildItemScaleCache()
	{
		var itemZooInstance = itemZoo.Instantiate() as Node3D;

		GetTree().CurrentScene.AddChild(itemZooInstance);
		itemZooInstance.Hide();

		foreach (var child in GenericUtils.NodeUtilities.FindChildren(itemZooInstance, (x) => !string.IsNullOrEmpty(x.SceneFilePath)))
		{
			var node3d = child as Node3D;
			itemScaleCache[node3d.SceneFilePath] = node3d.Scale;
		}
	}

	private async Task buildItemIconCache()
	{
		foreach (var item in allItems)
		{
			if (item.packedScene == null)
			{
				continue;
			}
			var texture = await iconRendererScene.getIconAsync(item.packedScene);
			itemIconCache[item.id] = texture;
		}
	}

	private Vector3 getItemScale(String scenePath)
	{
		if (!itemScaleCache.TryGetValue(scenePath, out Vector3 value))
		{
			return Vector3.One;
		}
		return value;
	}

	private Texture2D getItemTexture(ItemId itemId)
	{
		if (!itemIconCache.TryGetValue(itemId, out Texture2D value))
		{
			return null;
		}
		return value;
	}

	private void setupProjectile(ProjectileScene instance, CharacterScene character, Item item, Vector3 position, Vector3 velocity, CharacterScene lockedOnCharacter, int sceneControlledId)
	{ 
		if (item.id == ItemId.RemoteMine)
		{
			var remoteItem = allItems.FirstOrDefault((x) => x.id == ItemId.RemoteMineController);
			var slotIdx = character.inventory.getFirstUnusedSlot();
			Debug.Assert(slotIdx != -1);
			character.addItem(remoteItem, slotIdx, 1, currentProjId);
			
		}
		instance.setup(currentProjId, position, velocity, item.packedScene.Instantiate() as Node3D, getItemScale,
			(p, n) =>
			{
				if (item.id == ItemId.Knife)
				{
					instance.setAsRigidBody();
					alertNoise(p + n/2, knifeNoiseRange);
					setupItemInteractable(instance, item);
					return;
				}
				if (item.id == ItemId.AllyBrick)
				{
					instance.setAsRigidBody();
					setupItemInteractable(instance, item);
					return;
				}
				if (item.id == ItemId.Arrow)
				{
					instance.setAsRigidBody();
					setupItemInteractable(instance, item);
					return;
				}
				if (item.id == ItemId.Granade)
				{
					alertNoise(p + n/2, granadeNoiseRange);
					explode(p, granadeExplosionRange);
					instance.destroyed = true;
					return;
				}

				if (item.id == ItemId.ProximityMine)
				{
					instance.enabled = false;
					_ = instance.snapToSurfaceAsync(p, n);
					instance.setAsProximityDetector(proximityMineRange, (hb) =>
					{
						alertNoise(p + n/2, granadeNoiseRange);
						explode(p, granadeExplosionRange);
						instance.destroyed = true;
					});
					return;
				}

				if (item.id == ItemId.RemoteMine)
				{
					instance.enabled = false;
					_ = instance.snapToSurfaceAsync(p, n);
					return;
				}

				if (item.id == ItemId.FireCracker)
				{
					alertNoise(p + n/2, fireCrackerNoiseRange);
					instance.destroyed = true;
					return;
				}
				if (item.id == ItemId.MossSeeds)
				{
				
					instance.destroyed = true;
					foreach (var tile in collectAllMossAffectedTiles(p + n/2, mossArrowRange))
					{
						spawnMoss(tile);			
					}
					return;
				}
				if (item.id == ItemId.Brick)
				{
					alertNoise(p + n/2, brickNoiseRange);
					instance.setAsRigidBody();
					setupItemInteractable(instance, item);
					return;
				}
				if (item.id == ItemId.GrapplingHook)
				{
					
					var gridIdx = MathUtils.Functions.GetGridIdxFromPos(p, Vector3.One);
					//var p = MathUtils.Funtions.GetCenteredPositionFromGridIdx(gridIdx, Vector3.One);
					//DebugDraw3D.DrawSphere(p, 0.5f, null, 1);
					// if (world.getTile(gridIdx).material != Tile.Material.Wood)
					// {
					// 	instance.setAsRigidBody();
					// 	setupItemInteractable(instance, item);
					// 	return;
					// }

					var rope = spawnRope((instance.scene.FindChild("GHTail") as Node3D).GlobalPosition);
					instance.enabled = false;
					setupItemInteractable(instance, item, () => {rope.destroyed = true;});
					return;
				}
				instance.setAsRigidBody();
				setupItemInteractable(instance, item);
				return;

			},
			(hb) =>
			{
				if ((hb.GetParent() as CharacterScene) == character)
				{
					return;
				}
				if (item.id == ItemId.AllyBrick)
				{
					instance.destroyed = true;
					var character = hb.GetParent() as CharacterScene;
					var ai = getAiController(character.id);
					ai.setAlly(playerCharacterScene);
					return;
				}
				if (item.id == ItemId.Knife || item.id == ItemId.Arrow)
				{
					var characterHit = hb.GetParent() as CharacterScene;
					if (characterHit != playerCharacterScene)
					{	
						var aiController = getAiController(characterHit.id);
						aiController.setTargetAfterHitByProjectile(character);
					}
				}
				if (item.id == ItemId.Knife)
				{
					instance.enabled = false;
					instance.setAsFollowNode(hb);
					setupItemInteractable(instance, item);
					if (lockedOnCharacter != null)
					{
						lockedOnCharacter.hitBoxHead.Hit(new Definitions.DamageInfo{damage=10, isLethal=true});
					}
					hb.Hit(new Definitions.DamageInfo{damage=10, isLethal=true, 
						addKnockbackOnProjectile=true, projectileKnockBack=projKnockBackVelocity, projectileOrigin=position});
					return;
				}

				if (item.id == ItemId.Arrow)
				{
					hb.Hit(new Definitions.DamageInfo{damage=10, isLethal=true});
					if ((hb.GetParent() as CharacterScene) == playerCharacterScene)
					{
						instance.destroyed = true;
						return;
					}
					instance.enabled = false;
					setupItemInteractable(instance, item);
					return;
				}

				if (item.id == ItemId.Brick)
				{
					instance.destroyed = true;
					hb.Hit(new Definitions.DamageInfo{damage=1, isLethal=false});
					return;
				}
				if (item.id == ItemId.Granade)
				{
					alertNoise(hb.GlobalPosition, granadeNoiseRange);
					explode(hb.GlobalPosition, granadeExplosionRange);
					instance.destroyed = true;
					return;
				}
				if (item.id == ItemId.ProximityMine)
				{
					return;
				}
				if (item.id == ItemId.RemoteMine)
				{
					return;
				}
				instance.setAsRigidBody();
				setupItemInteractable(instance, item);

			}, sceneControlledId);
		projectiles[currentProjId] = instance;
		currentProjId += 1;
	}


	public float mossArrowRange = 3;
	public float mossLifetime = 5;

	public IEnumerable<Vector3I> collectAllMossAffectedTiles(Vector3 pos, float maxRange)
	{
		var posIdx = MathUtils.Functions.GetGridIdxFromPos(pos, Vector3.One);
		if (!isTileWalkable(posIdx))
		{
			return [];
		}
		var tiles = GenericUtils.GraphSearchUtils.FloodFill(posIdx, (x) =>
		{
			return MathUtils.Functions.getNeighbours6(x)
				.Where((n) => n.DistanceTo(posIdx) <= maxRange)
				.Where((n) => isTileWalkable(n));
		});

		return tiles;
	}

	public void spawnMoss(Vector3I tilePos)
	{
		var instance = mossScene.Instantiate() as MossScene;
		GetTree().CurrentScene.AddChild(instance);
		var pos = MathUtils.Functions.GetCenteredPositionFromGridIdx(tilePos, Vector3.One) + Vector3.Down/2;
		mossScenes.Add(instance);
		world.setTile(tilePos, world.getTile(tilePos) with {isMoss = true});
		instance.setup(pos, mossLifetime, () =>
		{
			instance.destroyed = true;
			world.setTile(tilePos, world.getTile(tilePos) with {isMoss = false});
		});
	}

	[Export]
	public PackedScene disguiseScene;

	private List<DisguiseScene> disguiseScenes = [];

	public void spawnDisguise(Vector3 position, CharacterScene.DisguiseType disguiseType)
	{
		var instance = disguiseScene.Instantiate() as DisguiseScene;	
		GetTree().CurrentScene.AddChild(instance);
		instance.setup(position + Vector3.Up, disguiseType);
		instance.interactable3D.canInteract = (x) =>
		{
			return instance.disguiseType != playerCharacterScene.disguiseWearing;
		};
		instance.interactable3D.onInteraction = (x) =>
		{
			if (playerCharacterScene.disguiseWearing != null)
			{
				spawnDisguise(instance.Position, playerCharacterScene.disguiseWearing.Value);
			}
			playerCharacterScene.setDisguise(instance.disguiseType);
			instance.QueueFree();
		};
		instance.interactable3D.getActionDescription = (canInteract) =>
		{
			if (!canInteract)
			{
				return "Already Wearing Disguise";
			}
			return $"Take Disguise ({instance.disguiseType})";
		};
		disguiseScenes.Add(instance);

	}

	private HashSet<ItemId> perks = [];
	[Export]
	public Label perkList;

	private void activatePerk(Item item)
	{
		perks.Add(item.id);
		switch (item.id)
		{
			case ItemId.SoldierBoots:
				playerCharacterScene.takeExplosionDamage = false;
				break;
			default:
				break;
		}
		var s = "";
		foreach (var perkId in perks)
		{
			s += allItems.First((x) => x.id == perkId).id.ToString() + "\n";
		}
		perkList.Text = s;
	}

	private void setupItemInteractable(ProjectileScene instance, Item item, Action pickedUpAction = null)
	{
		instance.interactable3D.SetEnabled(true);

		instance.interactable3D.canInteract = (x) =>
		{
			if (item.isPerk)
			{
				return true;
			}
			var slot = playerCharacterScene.inventory.getFirstAvailableSlot(new CharacterScene.ItemSlot{item=item});
			return slot != -1;
		};

		instance.interactable3D.onInteraction = (x) =>
		{
			instance.destroyed = true;
			if (item.isPerk)
			{
				activatePerk(item);
				return;
			}
			var newItemSlot = new CharacterScene.ItemSlot{item=item, itemSceneControlledId=instance.controlledSceneId};
			var slot = playerCharacterScene.inventory.getFirstAvailableSlot(newItemSlot);
			if (pickedUpAction != null)
			{
				pickedUpAction();
			}
			playerCharacterScene.inventory.addItem(newItemSlot, slot);
		};

		instance.interactable3D.getActionDescription = (available) =>
		{
			if (available)
			{
				return $"Pick Up {item.id}";
			}	
			return $"Invetory Full";
		};
	}

	private void setupItemBuyable(ProjectileScene instance, Item item, Action pickedUpAction = null)
	{
		instance.interactable3D.SetEnabled(true);

		instance.interactable3D.canInteract = (x) =>
		{
			if (!item.isPerk)
			{
				var slot = playerCharacterScene.inventory.getFirstAvailableSlot(new CharacterScene.ItemSlot{item=item});
				if (slot == -1)
				{
					return false;
				}
			}
			return playerMoneyAmount.value >= item.shopCost;
		};

		instance.interactable3D.onInteraction = (x) =>
		{
			instance.destroyed = true;
			playerMoneyAmount.increase(-item.shopCost);
			if (item.isPerk)
			{
				activatePerk(item);
				return;
			}
			var newItemSlot = new CharacterScene.ItemSlot{item=item, itemSceneControlledId=instance.controlledSceneId};
			var slot = playerCharacterScene.inventory.getFirstAvailableSlot(newItemSlot);
			if (pickedUpAction != null)
			{
				pickedUpAction();
			}
			playerCharacterScene.inventory.addItem(newItemSlot, slot);
		};

		instance.interactable3D.getActionDescription = (available) =>
		{
			if (available)
			{
				return $"Buy {item.id} ({item.shopCost}$)";
			}
			if (!item.isPerk)
			{	
				var slot = playerCharacterScene.inventory.getFirstAvailableSlot(new CharacterScene.ItemSlot{item=item});
				if (slot == -1)
				{
					return $"Inventory Full";
				}
			}
	
			return $"Cannot Afford";
		};
	}

	public IEnumerable<CharacterScene> collectCharactersInRange(Vector3 pos, float range)
	{
		var areas = PhysicsUtils.Queries.CollectAreasInRadius3D(this.GetWorld3D().DirectSpaceState, pos, Definitions.Layers.hitboxLayer, range);
		var affectedCharacters = areas.Select((x) => (x.GetParent()) as CharacterScene);
		return affectedCharacters.Distinct();
	}

	private AiController getAiController(int characterid)
	{
		return aiControllers[characterid-1];
	}
	
	public float explosionDamange = 100;
	public float projKnockBackVelocity = 5;
	public float explosionKnockBackVelocity = 15;

	[Export]
	public PackedScene explosionScene;
	public void explode(Vector3 pos, float range)
	{
		var areas = PhysicsUtils.Queries.CollectAreasInRadius3D(this.GetWorld3D().DirectSpaceState, pos, Definitions.Layers.hitboxLayer, range);
		foreach (var area in areas)
		{
			(area as HitBox3D).Hit(new Definitions.DamageInfo{
				damage=explosionDamange, 
				isExplosion = true, 
				explosionCenter = pos,
				explosionKnockBack = explosionKnockBackVelocity});
		}
		var instance = explosionScene.Instantiate() as ExplosionScene;
		GetTree().CurrentScene.AddChild(instance);
		instance.setup(pos, range);

	}

	public void alertNoise(Vector3 pos, float range)
	{
		var posIdx = Functions.GetGridIdxFromPos(pos, Vector3.One);
		var affectedCharacters = collectCharactersInRange(pos, range)
			.Where((x) => x != playerCharacterScene && !x.isDead && !x.isUnconcious);
		
		CharacterScene characterToAlert = null;
		var minPathLen = int.MaxValue;
		foreach (var character in affectedCharacters)
		{
			var pathLength = getPathLengthToNoiseSource(pos, character.Position, range);
			if (pathLength == -1)
			{
				continue;
			}
			if (pathLength < minPathLen)
			{
				characterToAlert = character;
				minPathLen = pathLength;
			}
		}
		if (characterToAlert == null)
		{
			return;
		}
		getAiController(characterToAlert.id).alertNoise(pos);

	}

	private int getPathLengthToNoiseSource(Vector3 noiseSource, Vector3 to, float maxRange)
	{
		var fromIdx = MathUtils.Functions.GetGridIdxFromPos(noiseSource, Vector3.One);
		var toIdx = MathUtils.Functions.GetGridIdxFromPos(to, Vector3.One);
		var path = GenericUtils.GraphSearchUtils.AStar(fromIdx, toIdx, 
			(x) => getNeighBourTiles(x, false).Where((x) => x.DistanceTo(fromIdx) < maxRange), 
			EqualityComparer<Vector3I>.Default, (a, b) => a.DistanceTo(b), (a, b) => a.DistanceTo(b), null);
		if (path.Count == 0)
		{
			return -1;
		}
		return path.Count;
	}

	public RopeScene spawnRope(Vector3 position)
	{
		var instance = ropeScene.Instantiate() as RopeScene;
		ropeParent.AddChild(instance);
		instance.setup(position);
		instance.interactable3D.onInteraction = (x) =>
		{
			playerCharacterScene.requestClimbRope(instance.getTop(), instance.getBottom());
		};
		ropeScenes.Add(instance);

		return instance;

	}

	public void spawnItem(ItemId itemId, Vector3 location, bool setAsBuyable=false)
	{
		var instance = projectileScene.Instantiate() as ProjectileScene;

		projectileParent.AddChild(instance);

		var item = allItems.First((x) => x.id == itemId);

		instance.setup(currentProjId, location, Vector3.Zero, 
			item.packedScene.Instantiate() as Node3D, getItemScale, 
			(p, n) => {}, (hb) => {} );
		instance.setAsRigidBody();
		if (setAsBuyable)
		{
			setupItemBuyable(instance, item);
		}
		else
		{
			setupItemInteractable(instance, item);
		}

		projectiles[currentProjId] = instance;
		currentProjId += 1;
	}

	private Camera3D getCamera()
	{
		return cameraYaw.GetChild(0).GetChild(0) as Camera3D;
	}
	private float maxGoalPathDistance = 15;
	private IEnumerable<Vector3> getPath(Vector3 from, Vector3 to, bool ignoreDoor)
	{
		var fromIdx = MathUtils.Functions.GetGridIdxFromPos(from, Vector3.One);
		var toIdx = MathUtils.Functions.GetGridIdxFromPos(to, Vector3.One);
		var path = GenericUtils.GraphSearchUtils.AStar(fromIdx, toIdx, 
			(x) => getNeighBourTiles(x, ignoreDoor).Where((x) => x.DistanceTo(fromIdx) < maxGoalPathDistance), 
			EqualityComparer<Vector3I>.Default, (a, b) => a.DistanceTo(b), (a, b) => a.DistanceTo(b), null, true );
		return path.Select((x) => {
			var pos = Functions.GetCenteredPositionFromGridIdx(x, Vector3.One) + Vector3.Down * 0.5f;
			return pos;
			});
	}

	private IEnumerable<Vector3I> getNeighBourTiles(Vector3I from, bool ignoreDoor)
	{
		var tileFrom = world.getTile(from);
		if (tileFrom.isRamp)
		{
			yield return from - Functions.toVec3I(tileFrom.facingDirection) + Vector3I.Up;	
			yield return from + Functions.toVec3I(tileFrom.facingDirection) + Vector3I.Down;	
			foreach (var neigh in Functions.getNeighbours4XZ(from))
			{
				if (world.getTile(neigh).type == Tile.Type.Free)
				{
					yield return neigh;
				}
			}
			yield break;
		}
		if (tileFrom.isTopOfRamp)
		{
			yield return from + Functions.toVec3I(tileFrom.facingDirection) + Vector3I.Down;
		}
		foreach (var x in getNeighBourTilesFlat(from, ignoreDoor))
		{
			yield return x;
		}
	}
	private IEnumerable<Vector3I> getNeighBourTilesFlat(Vector3I from, bool ignoreDoor)
	{
		return Functions.getNeighbours8XZAvoidCorners(from, (x) => world.getTile(x).type == Tile.Type.Solid)
				.Where((x) => 
				{
					var tile = world.getTile(x);
					if (tile.isRamp)
					{
						return true;
					}
					if (world.getTile(x + Vector3I.Down).type != Tile.Type.Solid)
					{
						return false;
					}
					if (ignoreDoor)
					{
						return true;
					}
					if (tile.doorId == -1)
					{
						return true;
					}
					
					return doorScenes[tile.doorId].isOpen;
				});
	}

	public bool checkCanShoot(Vector3 posA, Vector3 posB)
	{
		foreach (var point in getTilesBetweenPositions(posA, posB))
		{
			if (world.getTile(point).type == Tile.Type.Solid)
			{
				return false;
			}
		}
		return true;
	}

	public IEnumerable<Vector3I> getTilesBetweenPositions(Vector3 start, Vector3 end)
	{
		return GenericUtils.VoxelUtils.getAllTilesInLine(start, end);
	}

	private float maxTargetingQueryRange = 5;
	
	private Vector3? getTargetingPosition(Vector3 source, Vector3 target, float desiredRange)
	{
		var targetIdx = MathUtils.Functions.GetGridIdxFromPos(target, Vector3.One);
		var sourceIdx = MathUtils.Functions.GetGridIdxFromPos(source, Vector3.One);

		var allowedPositions = GenericUtils.GraphSearchUtils.FloodFill(sourceIdx, (x) =>
		{
			return MathUtils.Functions.getNeighbours6(x)
				.Where((pos) => world.getTile(pos).type == Tile.Type.Free)
				.Where((pos) => world.getTile(pos+Vector3I.Down).type == Tile.Type.Solid)
				.Where((pos) => pos.DistanceTo(sourceIdx) <= maxTargetingQueryRange);

		}).Where((x) => checkCanShoot(x+Vector3I.Up, target+ Vector3I.Up)).ToList();
		if (allowedPositions.Count == 0)
		{
			return null;
		}
		Func<Vector3I, float> score = (x) =>  - Math.Abs(x.DistanceTo(targetIdx) - desiredRange);
		var posIdx = allowedPositions.MaxBy(score);
		var minIdx = allowedPositions.MinBy(score);

		var maxScore = score(posIdx);
		var minScore = score(minIdx);

		var pos = MathUtils.Functions.GetCenteredPositionFromGridIdx(posIdx, Vector3.One);
		// GD.Print($"------------------Winning{score(posIdx)}");
		// foreach (var x in allowedPositions)
		// {
		// 	var s = score(x);
		// 	DebugDraw3D.DrawText(MathUtils.Funtions.GetCenteredPositionFromGridIdx(x, Vector3.One), $"{s:0.00}", 32, Godot.Colors.Red.Lerp(Godot.Colors.Green, (s - minScore)/(maxScore - minScore)), 3 );
		// 	GD.Print($"{s}");

		// }

		return pos;
	}

	public override void _PhysicsProcess(double delta)
	{
		process((float)delta);
	}

	private void process(float delta)
	{
		gameHsm.onProcess(delta);
	}

	private void processPlayerInput(float delta)
	{

		fPSCameraController3D.updateCamera(delta);
		playerController.process(delta);
		interactionHsm.onProcess(delta);
		playerCharacterScene.setDesiredAimDirection(-getCamera().GlobalBasis.Z);
	}

	private void cameraFollowPlayer()
	{
		cameraYaw.GlobalPosition = playerCharacterScene.getHeadPositionFirstPerson();
	}


	private List<int> projectilesIdToRemove = new List<int>(10);
	private void processObjects(float delta)
	{
		projectilesIdToRemove.Clear();
		foreach (var (key, val) in projectiles)
		{
			val.process(delta);
			if (val.destroyed)
			{
				val.QueueFree();
				projectilesIdToRemove.Add(key);
			}
		}
		foreach (var id in projectilesIdToRemove)
		{
			projectiles.Remove(id);
		}

		mossScenes.ForEach((x) =>
		{
			x.process(delta);
			if (x.destroyed)
			{
				x.QueueFree();
			}

		});
		mossScenes.RemoveAll((x) => x.destroyed);

		ropeScenes.ForEach((x) =>

		{
			if (x.destroyed)
			{
				x.QueueFree();
			}

		});
		ropeScenes.RemoveAll((x) => x.destroyed);
	}


	private void processDebug()
	{
		var playerTileIdx = MathUtils.Functions.GetGridIdxFromPos(playerCharacterScene.GlobalPosition, Vector3.One);
		var playerTile = world.getTile(playerTileIdx);
		DebugDraw2D.SetText("tile Idx: ", playerTileIdx.ToString());
		DebugDraw2D.SetText("tile Type: ", playerTile.type.ToString());
		DebugDraw2D.SetText("tile is ramp: ", playerTile.isRamp.ToString());
		DebugDraw2D.SetText("tile is door: ", (playerTile.doorId != -1).ToString());
		//debugLabel.Text = aiToDebug.modeHsm.getDebugString();
		//debugLabel.Text = playerCharacterScene.movementHsm.getDebugString();
		debugLabel.Text = aiCharacterToDebug.combatHsm.getDebugString();
		//debugLabel.Text = doorSceneToDebug.hsm.getDebugString();

		// DebugDraw3D.DrawSphere(MathUtils.Funtions.GetCenteredPositionFromGridIdx(playerTileIdx, Vector3.One), 0.25f, Colors.AliceBlue);
	}



	private float timeSinceLastFoostep;
	private float footstepCooldown = 0.5f;
	private float noiseFootStepRange = 5;
	public void playFootsteps(float delta)
	{
		if (playerCharacterScene.characterBody3D.Velocity.IsZeroApprox() || !playerCharacterScene.characterBody3D.IsOnFloor())
		{
			return;
		}
		timeSinceLastFoostep += delta;
		if(timeSinceLastFoostep > 1.0f/playerCharacterScene.speed.value)
		{
			timeSinceLastFoostep = 0;
			var gridIdx = MathUtils.Functions.GetGridIdxFromPos(playerCharacterScene.Position, Vector3.One);

	
			var blockUnder = world.getTile(gridIdx + Vector3I.Down);
			if(blockUnder.type == Tile.Type.Free || blockUnder.material == Tile.Material.None)
			{
				return;
			}
			var tile = world.getTile(gridIdx);

			if (tile.isMoss)
			{
				playStream(grassFootstep);
				return;
			}

			switch (blockUnder.material)
			{
				case Tile.Material.Grass:
					playStream(grassFootstep);
					break;
				case Tile.Material.Stone:
					playStream(stoneFootstep);
					break;
				case Tile.Material.Wood:
					playStream(woodFootstep);
					break;
				case Tile.Material.Metal:
					playStream(metalFootStep);
					foreach (var ai in aiControllers)
					{
						if (ai.checkCanSeeCharacter(playerCharacterScene))
						{
							return;
						}
					}
					alertNoise(playerCharacterScene.Position, noiseFootStepRange);
					break;
				
				default:
					break;
			}

		}
	}

	private void playStream(AudioStream stream)
	{
		footStepsAudioPlayer.Stream = stream;
		footStepsAudioPlayer.Play();
	}

	public float seeThroughRange = 7; 

	public override void _UnhandledInput(InputEvent e)
	{
		if (e.IsActionPressed("restart"))
		{
			if (OS.IsDebugBuild())
			{
				GetTree().ReloadCurrentScene();
			}
		}
		if (e.IsActionPressed("test"))
		{
			getTargetingPosition(new Vector3I(-2, 0, -1), playerCharacterScene.GlobalPosition, 4);
		}
		if (e.IsActionPressed("ui_cancel"))
		{
			if (Input.MouseMode == Input.MouseModeEnum.Visible)
			{
				Input.MouseMode = Input.MouseModeEnum.Captured;	
				return;
			}
			Input.MouseMode = Input.MouseModeEnum.Visible;
		}
		if (e.IsActionPressed("interact"))
		{
			interactionHsm.handleEvent(interactionConfirm);
		}
		if (e.IsActionPressed("see_through_mode"))
		{
			gameHsm.handleEvent(seeThroughRequest);
		}
		if (e.IsActionReleased("see_through_mode"))
		{
			gameHsm.handleEvent(seeThroughRequest);
		}
		if (e.IsActionPressed("toggle_map"))
		{
			gameHsm.handleEvent(mapToggleRequestEvent);
		}
		latestInputEvent = e;
		gameHsm.handleEvent(unhandledInputEvent);
	}

	
	private void updateAreaInfoLabel()
	{
		if(isCharacterInHostileArea(playerCharacterScene))
		{
			areaInfoLabel.Visible = true;
			areaInfoLabel.Text = "Hostile Area!";
			return;
		}
		areaInfoLabel.Visible = false;
	}



}
