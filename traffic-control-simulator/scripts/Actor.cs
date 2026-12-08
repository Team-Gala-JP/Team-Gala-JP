using Godot;
using System;

public partial class Actor : PathFollow2D
{
	public double Speed { get; set; } = 100;
	public double SimTime { get; set; } = 0.0;
	[Signal]
	public delegate void ReachedDestinationEventHandler(Actor actor);
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		Progress += (float)(Speed * delta);
		SimTime += delta;
		if(ProgressRatio >= 1.0)
		{
			EmitSignal(SignalName.ReachedDestination, this);
		}
	}
}
