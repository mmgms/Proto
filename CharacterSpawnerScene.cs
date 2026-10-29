using Godot;
using System;

public partial class CharacterSpawnerScene : Marker3D
{
	
	[Export]
	public bool isPlayer;

	[Export]
	public AiController.IdleMode idleMode;
	
}
