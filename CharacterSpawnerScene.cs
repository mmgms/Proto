using Godot;
using System;

public partial class CharacterSpawnerScene : Marker3D
{
	
	[Export]
	public bool isPlayer;

	[Export]
	public AiController.IdleMode idleMode;
	[Export]
	public bool hasKey;
	[Export]
	public Definitions.KeyId keyId;
	
}
