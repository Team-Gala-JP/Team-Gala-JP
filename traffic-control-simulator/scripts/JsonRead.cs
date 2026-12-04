using Godot;
using System.IO;
using Newtonsoft.Json;


public partial class JsonRead : Node
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		using (StreamReader reader = new StreamReader("json\\test.json"))
        {
            string json = reader.ReadToEnd();
            ConfigurationObject configObject = JsonConvert.DeserializeObject<ConfigurationObject>(json);
            GD.Print("Deserialized ConfigurationObject from test.json");
            GD.Print($"Position: {configObject.Position}");
            GD.Print($"Speed: {configObject.Speed}\n");
            foreach (var obj in configObject.Objects)
            {
                
                GD.Print($"Id: {obj.Id}, \nPosition: {obj.Position},");
                foreach (var connection in obj.Connections)
                {
                    GD.Print($"Connection: {connection},");
                }
                GD.Print("\n");
            }

        }
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
