using Godot;
using System;
using System.Collections.Generic;

public partial class ResultsTable : GridContainer
{
	IEnumerable<Row> rows;
    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
	{
		SqLiteCreate sqlite = new SqLiteCreate();
		rows = sqlite.GetTimeTableData();
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	
	}

	private void _on_load_button_pressed()
	{
		VBoxContainer column1 = (VBoxContainer)FindChild("Column 1");
		VBoxContainer column2 = (VBoxContainer)FindChild("Column 2");
		
		foreach(Label text in column1.GetChildren())
		{
			if (text.Name != "Column 1 Header")
				text.QueueFree();
		}
        foreach (Label text in column2.GetChildren())
        {
            if (text.Name != "Column 2 Header")
                text.QueueFree();
        }
        // Load from SQLite
        foreach (Row row in rows)
		{
			column1.AddChild(new Label { Text = row.TimeId.ToString() });
			column2.AddChild(new Label { Text = row.timestamp.ToString("F2") });
		}
	}
}

public struct Row
{
	public int TimeId { set; get; }
	public double timestamp { set; get; }
	public int JSONId { set; get; }
}