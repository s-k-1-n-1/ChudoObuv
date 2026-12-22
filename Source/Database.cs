using Microsoft.Data.Sqlite;

namespace ChudoObuv;

public static class Database
{
    public static SqliteConnection Open()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Database", "chudo_obuv.db");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Не найден файл базы данных: " + path);
        }
        SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder();
        builder.DataSource = path;
        builder.ForeignKeys = true;
        SqliteConnection connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }

    public static SqliteCommand CreateCommand(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach ((string Name, object Value) parameter in parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        }
        return command;
    }

    // Возвращает строки запроса: ключ словаря - имя столбца
    public static List<Dictionary<string, object>> Select(string sql, params (string Name, object Value)[] parameters)
    {
        List<Dictionary<string, object>> rows = new List<Dictionary<string, object>>();
        using SqliteConnection connection = Open();
        using SqliteCommand command = CreateCommand(connection, null, sql, parameters);
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            Dictionary<string, object> row = new Dictionary<string, object>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.GetValue(i);
            }
            rows.Add(row);
        }
        return rows;
    }
}
