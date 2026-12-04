using Godot;
using System.IO;
using Newtonsoft.Json;
using System.Collections.Generic;

public partial class JsonWrite : Node
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		ConfigurationObject configObject = new ConfigurationObject
        {
            Position = new Vector2(10, 20),
            Speed = 5,
            Objects = new List<PlacedObjects>
            {
                new PlacedObjects
                {
                    Id = 0,
                    Connections = new List<int> { 1, 2, 4 },
                    Position = new Vector2(5, 10)
                },
                new PlacedObjects
                {
                    Id = 1,
                    Connections = new List<int> { 0, 1, 9 },
                    Position = new Vector2(15, 25)
                }
            }
        };

		using (StreamWriter writer = File.CreateText("json\\test.json"))
        using (JsonTextWriter jsonWriter = new JsonTextWriter(writer))
        {
            jsonWriter.Formatting = Formatting.Indented;
            JsonSerializer serializer = new JsonSerializer();
            serializer.Serialize(jsonWriter, configObject);
        }
        GD.Print("Serialized ConfigurationObject to test.json");
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
