using Godot;
using Microsoft.Data.Sqlite;
using System;
using System.Data;
using Dapper;
using System.Collections.Generic;

public partial class SqLiteCreate : Node
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		const string CONN_STR = "Data Source=Test.db";

		using (IDbConnection connection = new SqliteConnection(CONN_STR))
		{
			connection.Open();

			string query = "CREATE TABLE IF NOT EXISTS JSONTable (JSONId INTEGER PRIMARY KEY AUTOINCREMENT, path TEXT)";

            connection.Execute(query);

            query = "CREATE TABLE IF NOT EXISTS TimeTable (TimeId INTEGER PRIMARY KEY AUTOINCREMENT, timestamp REAL, JSONId INTEGER NOT NULL, FOREIGN KEY (JSONId) REFERENCES JSONTable(JSONId))";

            connection.Execute(query);
        }
        
        InsertJSONTableData();
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}

	// Function for inserting data into TimeTable
	public void InsertTimeTableData(double timestamp, int jsonId = 1)
	{
        const string CONN_STR = "Data Source=Test.db";
        using (IDbConnection connection = new SqliteConnection(CONN_STR))
        {
            connection.Open();

            string insertQuery = "INSERT INTO TimeTable (timestamp, JSONId) VALUES (@Timestamp, @JSONId)";
            connection.Query(insertQuery, new { Timestamp = timestamp, JSONId = jsonId });
        }
    }
    // Function for inserting data into JSONTable
	public void InsertJSONTableData()
    {
        const string CONN_STR = "Data Source=Test.db";

        using (IDbConnection connection = new SqliteConnection(CONN_STR))
        {
            connection.Open();
            string insertQuery = "INSERT INTO JSONTable (path) SELECT @Path WHERE NOT EXISTS (SELECT 1 FROM JSONTable WHERE path = @Path)";
            connection.Query(insertQuery, new { Path = "/json/save01.json" });
        }
    }
    // Get data from TimeTable
    public IEnumerable<Row> GetTimeTableData()
    {
        const string CONN_STR = "Data Source=Test.db";

        using (IDbConnection connection = new SqliteConnection(CONN_STR))
        {
            connection.Open();

            string selectQuery = "SELECT TimeId, timestamp, JSONId FROM TimeTable";
            
            return connection.Query<Row>(selectQuery);
        }
    }
}
