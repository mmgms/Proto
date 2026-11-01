using Godot;
using System;

public partial class InventorySlotUi : PanelContainer
{
	[Export]
	public Label nameLabel;
	[Export]
	public Label stackedAmountLabel;
	[Export]
	public Control controlSelected;
	
	public void setup(string name, int stackedAmount, bool selected, bool canBeStacked)
	{
		nameLabel.Text = name;
		stackedAmountLabel.Visible = stackedAmount > 0 && canBeStacked;
		controlSelected.Visible = selected;
		stackedAmountLabel.Text = $"{stackedAmount}";
	}
}
