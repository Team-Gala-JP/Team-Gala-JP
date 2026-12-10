using Godot;
using Microsoft.Data.Sqlite;
using System;
using System.Data;
using Dapper;

public partial class SqLiteCreate : Node
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		const string CONN_STR = "Data Source=Test.db";

		using (IDbConnection connection = new SqliteConnection(CONN_STR))
		{
			connection.Open();

			string query = "CREATE TABLE IF NOT EXISTS JSONTable (JSONId INTEGER PRIMARY KEY AUTOINCREMENT, path TEXT);" +
							"CREATE TABLE IF NOT EXISTS TimeTable (TimeId INTEGER PRIMARY KEY AUTOINCREMENT, timestamp REAL, JSONId INTEGER, FOREIGN KEY (JSONId) REFERENCES JSONTable(JSONId))";

            connection.Query(query);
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
            string insertQuery = "IF NOT EXISTS (SELECT * FROM JSONTable WHERE path = @Path) INSERT INTO JSONTable (path) VALUES (@Path)";
            connection.Query(insertQuery, new { Path = "/json/save01.json" });
        }
    }
    // Get data from TimeTable
    public IEnumerable<(int TimeId, double Timestamp, int JSONId)> GetTimeTableData()
    {
        const string CONN_STR = "Data Source=Test.db";

        using (IDbConnection connection = new SqliteConnection(CONN_STR))
        {
            connection.Open();

            string selectQuery = "SELECT TimeId, timestamp, JSONId FROM TimeTable";
            
            return connection.Query<(int TimeId, double Timestamp, int JSONId)>(selectQuery);
        }
    }
}
