using System.Data;
using Microsoft.Data.Sqlite;

namespace JSGanadero.Data.Db
{
    public static class DbConnectionFactory
    {
        public static IDbConnection Create()
        {
            var cs = new SqliteConnectionStringBuilder
            {
                DataSource = DbPaths.GetDbFilePath(),
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared
            }.ToString();

            var conn = new SqliteConnection(cs);
            conn.Open();

            // Recomendaciones SQLite
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
PRAGMA foreign_keys = ON;
PRAGMA journal_mode = WAL;
PRAGMA synchronous = NORMAL;
";
            cmd.ExecuteNonQuery();

            return conn;
        }
    }
}