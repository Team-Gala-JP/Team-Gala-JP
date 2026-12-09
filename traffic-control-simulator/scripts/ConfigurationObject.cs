using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Godot;

public class ConfigurationObject
{
    [JsonProperty("GlobalPosition")]
    public Vector3 Position { get; set; }

    [JsonProperty("Speed")]
    public double Speed { get; set; }
}