using Godot;
using Microsoft.Data.Sqlite;
using System;
using System.Data;
using Dapper;

public partial class SqLiteTest : Node
{
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		string connectionString = "Data Source=Test.db";

		using (IDbConnection connection = new SqliteConnection(connectionString))
		{
			connection.Open();

			//string query = "CREATE TABLE IF NOT EXISTS TestTable (TestId INTEGER PRIMARY KEY AUTOINCREMENT, TestName TEXT)";
			//string query = "INSERT INTO TestTable (TestName) VALUES ('Test Name')";
            string query = "SELECT * FROM TestTable";

            var results = connection.Query(query);

            foreach (var row in results)
            {
                GD.Print($"TestId: {row.TestId}, TestName: {row.TestName}");
            }
		}
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
