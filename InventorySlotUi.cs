using Godot;
using System;

public partial class InventorySlotUi : PanelContainer
{
	[Export]
	public Label nameLabel;
	[Export]
	public TextureRect icon;
	[Export]
	public Label stackedAmountLabel;
	[Export]
	public Control controlSelected;
	
	public void setup(string name, Texture2D texture, int stackedAmount, bool selected, bool canBeStacked)
	{
		this.CustomMaximumSize = Definitions.UI.itemIconSize;
		this.CustomMinimumSize = Definitions.UI.itemIconSize;
		//nameLabel.Text = name;
		icon.Texture = texture;
		stackedAmountLabel.Visible = stackedAmount > 0 && canBeStacked;
		controlSelected.Visible = selected;
		stackedAmountLabel.Text = $"{stackedAmount}";
	}
}
