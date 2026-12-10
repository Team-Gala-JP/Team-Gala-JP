using Godot;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;

public partial class JsonWrite : Node
{
    public void Save(double speed, Vector3 position)
    {
        string directory = ProjectSettings.GlobalizePath("user://json");
        Directory.CreateDirectory(directory);
        string filePath = Path.Combine(directory, "save01.json");
        ConfigurationObject configObject = new ConfigurationObject { Speed = speed, Position = position };

        string json = JsonConvert.SerializeObject(configObject, Formatting.Indented);
        File.WriteAllText(filePath, json);
        GD.Print("Serialized ConfigurationObject to save01.json");
    }
}
