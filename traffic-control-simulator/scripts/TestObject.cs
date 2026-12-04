using Newtonsoft.Json;
using System;

public class TestObject
{
    [JsonProperty("name")]
    public string Name { get; set; }

    [JsonProperty("value")]
    public int Value { get; set; }

    [JsonProperty("nestedObject")]
    public NestedObject NestedObject { get; set; }
}

public class NestedObject
{
    [JsonProperty("NestedName")]
    public string NestedName { get; set; }

    [JsonProperty("NestedValue")]
    public int NestedValue { get; set; }
}