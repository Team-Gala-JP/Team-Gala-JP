using Godot;
using System.IO;
using System;
using Newtonsoft.Json;

public partial class JsonTest : Node
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		TestObject testObject = new TestObject
        {
            Name = "Test",
            Value = 42,
            NestedObject = new NestedObject
            {
                NestedName = "Nested Test",
                NestedValue = 100
            }
        };

		using (StreamWriter writer = File.CreateText("json\\test.json"))
        using (JsonTextWriter jsonWriter = new JsonTextWriter(writer))
        {
            jsonWriter.Formatting = Formatting.Indented;
            JsonSerializer serializer = new JsonSerializer();
            serializer.Serialize(jsonWriter, testObject);
        }
        GD.Print("Serialized TestObject to test.json");
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
