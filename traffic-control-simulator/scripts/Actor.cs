using Godot;
using System;

public partial class Actor : PathFollow2D
{
	public double Speed { get; set; } = 100;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		this.Progress += (float)(Speed * delta);
	}
}
