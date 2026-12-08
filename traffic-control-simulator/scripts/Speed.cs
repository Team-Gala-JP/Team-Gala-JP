using Godot;
using System;

public partial class Speed : HSlider
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}

    public override void _ValueChanged(double newValue)
    {
		Label SpeedLabel = (Label)FindChild("SpeedLabel");
		SpeedLabel.Text = newValue.ToString("F1");
        base._ValueChanged(newValue);
    }
}
