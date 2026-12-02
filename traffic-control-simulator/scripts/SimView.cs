using Godot;
using System;

public partial class SimView : Node2D
{
	HSlider Speed;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Speed = (HSlider)FindChild("Speed");
		Speed.Changed += ChangeTimeScale;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		
	}
	private void ChangeTimeScale()
	{
        Console.WriteLine("Scale Changed");
	}
}
