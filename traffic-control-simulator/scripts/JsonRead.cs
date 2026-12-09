using Godot;
using System.IO;
using Newtonsoft.Json;


public partial class JsonRead : Node
{
    public Vector3 GetPosition()
    {
        using (StreamReader reader = new StreamReader("json\\save01.json"))
        {
            string json = reader.ReadToEnd();
            ConfigurationObject configObject = JsonConvert.DeserializeObject<ConfigurationObject>(json);
            
            return configObject.Position;
        }
    }

    public double GetSpeed()
    {
        using (StreamReader reader = new StreamReader("json\\save01.json"))
        {
            string json = reader.ReadToEnd();
            ConfigurationObject configObject = JsonConvert.DeserializeObject<ConfigurationObject>(json);

            return configObject.Speed;
        }
    }
}
