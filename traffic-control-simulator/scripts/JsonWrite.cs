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
        ConfigurationObject configObject = new ConfigurationObject { Speed = speed, Position = position };

        string json = JsonConvert.SerializeObject(configObject, Formatting.Indented);
        File.WriteAllText("json\\save01.json", json);
        GD.Print("Serialized ConfigurationObject to save01.json");
    }
}
