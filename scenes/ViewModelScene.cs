using Godot;
using System;
using System.Threading.Tasks;

public partial class ViewModelScene : Node3D
{
	[Export]
	public Node3D itemParent;
	[Export]
	public AudioStreamPlayer audioStreamPlayer;
	[Export]
	public AudioStream shootStream;
	[Export]
	public AudioStream reloadStream;
	[Export]
	public AudioStream pillsStream;

	public void playAudio(AudioStreamPlayer player, AudioStream audioStream)
	{
		player.Stream = audioStream;
		player.Play();
	}

	private Node3D itemScaleParent;

	private Node3D currentItem;

	private Transform3D itemParentOriginalTransform;
	private Transform3D itemLocalTransform;

	private float viewModelFov = 45;

	private Func<String, Vector3> getItemScale;

	public void setup(Func<String, Vector3> getItemScale)
	{
		itemScaleParent = new Node3D();
		itemParent.AddChild(itemScaleParent);
		itemParentOriginalTransform = Transform3D.Identity.Translated(new Vector3(0.2f, -0.1f, 0)).RotatedLocal(Vector3.Up, Mathf.Pi);
		itemParent.Transform = Transform3D.Identity;
		this.getItemScale = getItemScale;
	}

	public (Vector3, Vector3) getThrowPositionDirection()
	{
		return (itemScaleParent.GlobalPosition, itemScaleParent.GlobalTransform.Basis.Z);
	}

	Tween tween;

	private void killTween()
	{
		if (tween != null && tween.IsRunning())
		{
			tween.Kill();
		}
	}
	public async Task equipItem(Item item, float duration)
	{
		killTween();
		tween = GetTree().CreateTween();
		var downTrasform = itemParentOriginalTransform.Translated(Vector3.Down * 0.5f);
		tween.TweenProperty(itemParent, "transform", downTrasform, duration);
		await ToSignal(tween, Tween.SignalName.Finished);
		if (item == null)
		{
			itemParent.Transform = itemParentOriginalTransform;
			itemScaleParent.Transform = Transform3D.Identity;
			return;
		}

		if (currentItem != null)
		{
			currentItem.QueueFree();
			currentItem = null;
		}
		var instance = item.packedScene.Instantiate() as Node3D;
		overrideFovViewModel(instance);

		itemScaleParent.Transform = Transform3D.Identity;
		itemScaleParent.AddChild(instance);

		var scale = getItemScale(instance.SceneFilePath);
		instance.Scale = scale;


		currentItem = instance;

		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await GetTree().ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		var aabb = GenericUtils.NodeUtilities.GetSceneLocalAabb(itemScaleParent);
		var zOffset = -aabb.Position.Z;

		// GD.Print($"{item.id} -> {aabb.Size}");
		// GD.Print($"{item.id} -> {aabb.Position}");
		// GD.Print($"{item.id} -> {aabb.End}");
		// itemLocalTransform = Transform3D.Identity.Translated(new Vector3(Mathf.Abs(localPos.X), 0, Mathf.Abs(localPos.Z)));
		// itemLocalTransform = Transform3D.Identity.Translated(new Vector3(0.01f, -0.1f, Mathf.Abs(localPos.Z)));
		// GD.Print($"{item.id} -> {zOffset}");


		itemLocalTransform = Transform3D.Identity.Translated(new Vector3(0, 0, zOffset + 0.3f));
		itemScaleParent.Transform = itemLocalTransform;

		tween = GetTree().CreateTween();
		tween.TweenProperty(itemParent, "transform", itemParentOriginalTransform, duration);
	}

	private void overrideFovViewModel(Node3D instance)
	{
		foreach (var child in GenericUtils.NodeUtilities.FindChildren(instance, (x) => x is MeshInstance3D))
		{
			var mesh = child as MeshInstance3D;
			var material = (mesh.MaterialOverride) as StandardMaterial3D;
			if (material == null)
			{
				continue;
			}
			var copy = material.Duplicate() as StandardMaterial3D;
			copy.UseFovOverride = true;
			copy.FovOverride = viewModelFov;
			mesh.MaterialOverride = copy as StandardMaterial3D;
		}
	}


	public void shoot(float duration)
	{
		killTween();
		playAudio(audioStreamPlayer, shootStream);
		tween = GetTree().CreateTween();
		itemParent.Transform = itemParentOriginalTransform.Rotated(Vector3.Right, Mathf.DegToRad(20));
		tween.TweenProperty(itemParent, "transform", itemParentOriginalTransform, duration);
	}

	public void reload(float duration)
	{
		killTween();

		playAudio(audioStreamPlayer, reloadStream);

		tween = GetTree().CreateTween();
		itemParent.Transform = itemParentOriginalTransform.Translated(Vector3.Back * 0.5f);
		tween.TweenProperty(itemParent, "transform", itemParentOriginalTransform, duration);
	}

	public void chargeThrow()
	{
		
	}

	public void unChargeThrow()
	{
		
	}

	public void releaseThrow(float duration)
	{
		if (currentItem == null)
		{
			return;
		}
		currentItem.QueueFree();
		currentItem = null;
	}

	public void aim()
	{
		killTween();
		tween = GetTree().CreateTween();
		var aimTransform = itemParentOriginalTransform.Translated(-Vector3.Right  * itemParentOriginalTransform.Origin.X);
		tween.TweenProperty(itemParent, "transform", aimTransform, 0.1f);
		
	}
	public void unAim()
	{
		killTween();
		tween = GetTree().CreateTween();
		tween.TweenProperty(itemParent, "transform", itemParentOriginalTransform, 0.1f);
		
	}

	public void use(Item item, float duration)
	{
		killTween();
		if (item.id == ItemId.SpeedPills || item.id == ItemId.HealthPills)
		{
			playAudio(audioStreamPlayer, pillsStream);
		}
		tween = GetTree().CreateTween();
		itemParent.Transform = itemParentOriginalTransform.Translated((Vector3.Up + Vector3.Back) * 0.5f);
		tween.TweenProperty(itemParent, "transform", itemParentOriginalTransform, duration);
		
	}
}
