using System;
using System.Threading.Tasks;
using Godot;

public partial class IconRendererScene: Node3D
{
	[Export]
	public Camera3D camera3D;
	[Export]
	public Node3D sceneParent;
	[Export]
	public SubViewport subViewport;

	public void setup(Vector2I iconSize)
	{
		//subViewport.Size = iconSize;
		camera3D.Fov = 45;
	}

	public async Task<Texture2D> getIconAsync(PackedScene packedScene)
	{
		foreach (var child in sceneParent.GetChildren())
		{
			child.QueueFree();
		}
		var instance = packedScene.Instantiate() as Node3D;
		sceneParent.AddChild(instance);

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		var aabb = GenericUtils.NodeUtilities.GetSceneLocalAabb(sceneParent);
		
		camera3D.Position = aabb.GetCenter() + new Vector3(1, 1, 1) * aabb.Size.Z * 0.8f;
		camera3D.LookAt(aabb.GetCenter());
		// camera3D.Position = - camera3D.Position.DirectionTo(Vector3.Zero) * (camera3D.Position.Length() *  2.5f);

		// camera3D.Position = Vector3.Back * 10;
		// GD.Print($"{packedScene.ResourcePath} -> {aabb.Size}");
		// GD.Print($"{packedScene.ResourcePath} -> {camera3D.Position}");
		subViewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;

		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

		var image = subViewport.GetTexture().GetImage(); 
		var texture = ImageTexture.CreateFromImage(image);
		return texture;
	}
}