using Godot;
using System;

public partial class Launcher : Node
{
	private string mainScene = "res://main.tscn";
	private string testProcGen3dScene = "res://tests/TestProcGen3D.tscn";
	public override void _Ready()
	{
		_ = launchScene();
	}

	private async System.Threading.Tasks.Task launchScene()
	{
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		// GetTree().ChangeSceneToFile(mainScene);
		GetTree().ChangeSceneToFile(testProcGen3dScene);
	}
}
