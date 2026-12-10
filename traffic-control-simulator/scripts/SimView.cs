using Godot;
using Godot.Collections;
using System;
using System.Linq;
using TrafficControlSimulator.Map;

public partial class SimView : Node2D
{
	HSlider Speed;
	Button StartButton;
	bool simActive = false;
	Button SaveButton;
	Actor actor;
	int _numChildren = 1;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Speed = (HSlider)FindChild("Speed");
		Speed.ValueChanged += ChangeActorSpeed;

		StartButton = (Button)FindChild("Start Button");
		StartButton.Pressed += StartButtonPressed;

		SaveButton = (Button)FindChild("Save Button");
		SaveButton.Pressed += SaveButtonPressed;

		actor = (Actor)FindChild("Actor");
		actor.SetProcess(false);

        //Load map position from JSON file
        string filePath = ProjectSettings.GlobalizePath(
            "user://json/save01.json"
        );
        if (System.IO.File.Exists(filePath))
        {
            JsonRead jsonRead = (JsonRead)FindChild("JsonRead");
			MapView mapView = (MapView)FindChild("MapView");
            Vector3 location = jsonRead.GetPosition();
			mapView.CenterOn(location.X, location.Y, location.Z);

			double speed = jsonRead.GetSpeed();
			Speed.Value = speed;
        }
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		
	}

	private void ChangeActorSpeed(double newValue)
	{
		actor.Speed = newValue;
	}

	private void StartButtonPressed()
	{
		// Nodes have a processing boolean that skips the _Process method when false
		actor.SetProcess(!actor.IsProcessing());
		if (actor.IsProcessing())
			StartButton.Text = "Pause";
		else
			StartButton.Text = "Start";
	}

	private void SaveButtonPressed()
	{
		GD.Print("SAVE!");
		//write to JSON
		JsonWrite jsonWrite = (JsonWrite)FindChild("JsonWrite");
		MapView mapview = (MapView)FindChild("MapView");
        jsonWrite.Save(actor.Speed, mapview.Location);
    }

	private void _on_actor_reached_destination(Actor actor)
	{
		GD.Print("Actor Reached destination.");
		actor.SetProcess(false);
		--_numChildren;
		if(_numChildren <= 0)
		{
			StartButton.Disabled = true;
			StartButton.Text = "Done";
			EndSim();
		}
	}

	private void EndSim()
	{
		//write to SQLite
		SqLiteCreate sqlite = new SqLiteCreate();
		sqlite.InsertTimeTableData(actor.SimTime);
	}
}
