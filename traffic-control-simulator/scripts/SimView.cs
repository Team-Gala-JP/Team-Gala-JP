using Godot;
using Godot.Collections;
using System;
using System.Linq;

public partial class SimView : Node2D
{
	HSlider Speed;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Speed = (HSlider)FindChild("Speed");
		Speed.ValueChanged += ChangeActorSpeed;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		
	}
	private void ChangeActorSpeed(double newValue)
	{
		Actor actor = (Actor)FindChild("Actor");
		actor.Speed = newValue;
	}
}
