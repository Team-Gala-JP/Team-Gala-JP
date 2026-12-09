using Godot;
using System;
using System.Collections.Generic;

public partial class ResultsTable : GridContainer
{
	IEnumerable<Row> rows;
    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
	{
		rows = new List<Row> { new Row { id = 0, time = 2.0}, new Row { id = 1, time = 3.0 } };
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	
	}

	private void _on_load_button_pressed()
	{
		VBoxContainer column1 = (VBoxContainer)FindChild("Column 1");
		VBoxContainer column2 = (VBoxContainer)FindChild("Column 2");
		// Load from SQLite
		foreach(Row row in rows)
		{
			column1.AddChild(new Label { Text = row.id.ToString() });
			column2.AddChild(new Label { Text = row.time.ToString("F2") });
		}
	}
}

public struct Row
{
	public int id { set; get; }
	public double time { set; get; }
}