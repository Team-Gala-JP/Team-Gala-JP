using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Godot;

public class ConfigurationObject
{
    [JsonProperty("GlobalPosition")]
    public Vector2 Position { get; set; }

    [JsonProperty("Objects")]
    public List<PlacedObjects> Objects { get; set; }

    [JsonProperty("Speed")]
    public double Speed { get; set; }
}

public class PlacedObjects
{
    [JsonProperty("Id")]
    public int Id { get; set; }

    [JsonProperty("Connections")]
    public List<int> Connections { get; set; }

    [JsonProperty("Position")] // This is only for proof of concept project, to be changed for real project
    public Vector2 Position { get; set; }


}