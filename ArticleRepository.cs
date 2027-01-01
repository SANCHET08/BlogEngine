using BlogEngine.Models;
using Microsoft.Data.SqlClient;

namespace BlogEngine.Repositories
{
    public sealed class ArticleRepository(IConfiguration configuration)
    {
        internal string ConnectionString { get; } = configuration.GetConnectionString("BlogConnection")
            ?? throw new InvalidOperationException("BlogConnection is missing.");

        public List<Article> List(bool latest = false)
        {
            using var con = new SqlConnection(ConnectionString);
            using var cmd = con.CreateCommand();
            cmd.CommandText = latest
                ? "SELECT TOP (3) * FROM Articles ORDER BY CreatedDate DESC, ArticleID DESC"
                : "SELECT * FROM Articles ORDER BY CreatedDate DESC";
            con.Open();
            using var rows = cmd.ExecuteReader();
            var result = new List<Article>();
            while (rows.Read()) result.Add(ReadArticle(rows));
            return result;
        }

        public IEnumerable<(string Title, string Content)> OtherArticles(int? excludeId)
        {
            using var con = new SqlConnection(ConnectionString);
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Title, Content FROM Articles WHERE @id IS NULL OR ArticleID <> @id";
            cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = (object?)excludeId ?? DBNull.Value;
            con.Open();
            using var rows = cmd.ExecuteReader();
            while (rows.Read())
                yield return (rows["Title"].ToString() ?? "", rows["Content"].ToString() ?? "");
        }

        internal static Article ReadArticle(SqlDataReader reader)
        {
            return new Article
            {
                AuthorName = reader["AuthorName"] as string,
                ArticleID = Convert.ToInt32(reader["ArticleID"]),
                Title = reader["Title"].ToString() ?? string.Empty,
                Content = reader["Content"].ToString() ?? string.Empty,
                Category = reader["Category"].ToString() ?? string.Empty,
                Views = Convert.ToInt32(reader["Views"]),
                CreatedDate = Convert.ToDateTime(reader["CreatedDate"])
            };
        }
    }
}