using Godot;
using System.IO;
using Newtonsoft.Json;


public partial class JsonRead : Node
{
    private ConfigurationObject LoadConfiguration()
    {
        string filePath = ProjectSettings.GlobalizePath(
            "user://json/save01.json"
        );

        if (!File.Exists(filePath))
        {
            GD.PrintErr("Save file does not exist: " + filePath);
            return null;
        }

        using (StreamReader reader = new StreamReader(filePath))
        {
            string json = reader.ReadToEnd();

            return JsonConvert.DeserializeObject<ConfigurationObject>(json);
        }
    }

    public Vector3 GetPosition()
    {
        ConfigurationObject configObject = LoadConfiguration();
            
        return configObject.Position;
    }

    public double GetSpeed()
    {
        ConfigurationObject configObject = LoadConfiguration();

        return configObject.Speed;
    }
}
