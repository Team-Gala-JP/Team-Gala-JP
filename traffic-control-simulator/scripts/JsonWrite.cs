using Godot;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;

public partial class JsonWrite : Node
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        InitialWrite();
        List<PlacedObjects> Objects = new List<PlacedObjects>{
            new PlacedObjects
            {
                Id = 1,
                Connections = new List<int> { 0, 7 },
                Position = new Vector2(100, 200)
            },
            new PlacedObjects
            {
                Id = 2,
                Connections = new List<int> { 0, 3 },
                Position = new Vector2(300, 400)
            }
        };
        ModifyData("Objects", Objects);
        ModifyData("Speed", 200.0);

    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}

    public void ModifyData(string key, object value)
    {
        JObject jsonObject;
        using (StreamReader reader = new StreamReader("json\\test.json"))
        {
            string json = reader.ReadToEnd();
            jsonObject = JObject.Parse(json);

            jsonObject[key] = JToken.FromObject(value);
            
        }
        using (StreamWriter writer = new StreamWriter("json\\test.json"))
        using (JsonTextWriter jsonWriter = new JsonTextWriter(writer))
        {
            jsonWriter.Formatting = Formatting.Indented;
            JsonSerializer serializer = new JsonSerializer();
            serializer.Serialize(jsonWriter, jsonObject);
        }

        GD.Print("Serialized ConfigurationObject to test.json");
    }

    public void InitialWrite()
    {
        ConfigurationObject configObject = new ConfigurationObject
        {
            Position = new Vector2(0, 0),
            Speed = 100.0,
            Objects = new List<PlacedObjects>
            {
                new PlacedObjects
                {
                    Id = 1,
                    Connections = new List<int> { 0, 7 },
                    Position = new Vector2(100, 200)
                },
                new PlacedObjects
                {
                    Id = 2,
                    Connections = new List<int> { 0, 3 },
                    Position = new Vector2(300, 400)
                }
            }
        };
        string json = JsonConvert.SerializeObject(configObject, Formatting.Indented);
        File.WriteAllText("json\\test.json", json);
        GD.Print("Serialized ConfigurationObject to test.json");
    }
}
