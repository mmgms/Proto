using Godot;
using System;

public partial class AggroWaypointUiScene : Control
{
	[Export]
	public ProgressBar progressBar;
	[Export]
	public TextureRect icon;
	public void setPercentage(float perc)
	{
		progressBar.Value = perc * 100;
		(icon.Material as ShaderMaterial).SetShaderParameter("Percentage", perc);
		
	}
}
