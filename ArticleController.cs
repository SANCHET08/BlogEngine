using Microsoft.AspNetCore.Authorization;
using BlogEngine.Repositories;
using BlogEngine.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using BlogEngine.Models;

namespace BlogEngine.Controllers
{
    public class ArticleController : Controller
    {
        private readonly IMemoryCache _cache;

        private readonly ArticleRepository _repository;
        private string connectionString => _repository.ConnectionString;

        public ArticleController(IMemoryCache cache, ArticleRepository repository)
        {
            _cache = cache;
            _repository = repository;
        }

        public IActionResult Index() => View(_repository.List());

        [HttpGet("/articles/{year:int}/{id:int}/{slug}", Name = "articleDetails")]
        public IActionResult Read(int year, int id, string slug) => Details(id);

        public IActionResult Details(int id)
        {
            var key = "Article_" + id;
            using var con = new SqlConnection(connectionString);
            con.Open();
            using var count = new SqlCommand(
                "UPDATE Articles SET Views = Views + 1 OUTPUT INSERTED.Views WHERE ArticleID = @id", con);
            count.Parameters.AddWithValue("@id", id);
            if (count.ExecuteScalar() is not int views) return NotFound();

            if (!_cache.TryGetValue<Article>(key, out var cached) || cached == null)
            {
                using var cmd = new SqlCommand("SELECT * FROM Articles WHERE ArticleID = @id", con);
                cmd.Parameters.AddWithValue("@id", id);
                using var rows = cmd.ExecuteReader();
                if (!rows.Read()) return NotFound();
                cached = ArticleRepository.ReadArticle(rows);
                _cache.Set(key, cached, TimeSpan.FromMinutes(5));
            }

            // Keep the count local to this request.
            if (cached.AuthorName != null) ViewData["Theme"] = BlogTheme.Get(cached.AuthorName);
            return View("Details", new Article
            {
                AuthorName = cached.AuthorName, ArticleID = cached.ArticleID, Title = cached.Title, Content = cached.Content,
                CreatedDate = cached.CreatedDate, Category = cached.Category, Views = views
            });
        }

        private bool NeedsReview(Article article, int? excludeId, bool reviewed)
        {
            if (!ModelState.IsValid) return true;
            if (reviewed) return false;
            var matches = OriginalityChecker.FindMatches(article.Content, _repository.OtherArticles(excludeId));
            if (matches.Count == 0) return false;
            ViewData["Matches"] = matches;
            return true;
        }

        private List<Article> Publications() => _repository.List()
            .Where(a => User.IsInRole("Admin") || a.AuthorName == User.Identity!.Name).ToList();

        [Authorize(Roles = "Writer,Admin")]
        public IActionResult Desk()
        {
            ViewData["Desk"] = true;
            ViewData["Title"] = User.IsInRole("Admin") ? "All publications" : "My articles";
            ViewData["Theme"] = BlogTheme.Get(User.Identity!.Name!);
            return View("Index", Publications());
        }

        [HttpGet("/writers/{name}", Name = "writerPage")]
        public IActionResult Writer(string name)
        {
            var posts = _repository.List().Where(a => a.AuthorName == name).ToList();
            if (posts.Count == 0) return NotFound();
            ViewData["Title"] = $"Stories by {name}";
            ViewData["Theme"] = BlogTheme.Get(name);
            return View("Index", posts);
        }

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Writer,Admin")]
        public IActionResult Design(string theme)
        {
            if (theme is not ("paper" or "journal" or "midnight")) return BadRequest();
            BlogTheme.Save(User.Identity!.Name!, theme);
            return RedirectToAction(nameof(Desk));
        }

        [HttpGet, Authorize(Roles = "Writer,Admin")]
        public IActionResult Archive()
        {
            var bytes = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(Publications(),
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            return File(bytes, "application/json", "articles.json");
        }

        private void AddOwner(SqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@admin", User.IsInRole("Admin"));
            cmd.Parameters.AddWithValue("@owner", User.Identity!.Name!);
        }

        // Create GET
        [Authorize(Roles = "Writer,Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // Create POST
        [Authorize(Roles = "Writer,Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Create(Article article, bool reviewed = false)
        {
            if (NeedsReview(article, null, reviewed)) return View(article);

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = @"
                    INSERT INTO Articles
                    (Title, Content, Category, Views, CreatedDate, AuthorName)
                    VALUES
                    (@Title, @Content, @Category, 0, GETDATE(), @owner)";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@owner", User.Identity!.Name!);
                cmd.Parameters.AddWithValue("@Title", article.Title);
                cmd.Parameters.AddWithValue("@Content", article.Content);
                cmd.Parameters.AddWithValue("@Category", article.Category);

                con.Open();
                cmd.ExecuteNonQuery();
            }

            return RedirectToAction("Desk");
        }

        // Edit GET
        [Authorize(Roles = "Writer,Admin")]
        [HttpGet]
        public IActionResult Edit(int id)
        {
            Article? article = null;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query =
                    "SELECT * FROM Articles WHERE ArticleID = @id AND (@admin = 1 OR AuthorName = @owner)";

                SqlCommand cmd = new SqlCommand(query, con);
                AddOwner(cmd);
                cmd.Parameters.AddWithValue("@id", id);

                con.Open();

                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    article = ArticleRepository.ReadArticle(reader);
                }
            }

            if (article == null)
            {
                return NotFound();
            }

            return View(article);
        }

        // Edit POST
        [Authorize(Roles = "Writer,Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Edit(Article article, bool reviewed = false)
        {
            if (NeedsReview(article, article.ArticleID, reviewed)) return View(article);

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = @"
                    UPDATE Articles
                    SET Title = @Title,
                        Content = @Content,
                        Category = @Category
                    WHERE ArticleID = @id AND (@admin = 1 OR AuthorName = @owner)";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@Title", article.Title);
                cmd.Parameters.AddWithValue("@Content", article.Content);
                cmd.Parameters.AddWithValue("@Category", article.Category);
                AddOwner(cmd);
                cmd.Parameters.AddWithValue("@id", article.ArticleID);

                con.Open();
                if (cmd.ExecuteNonQuery() == 0) return NotFound();
            }

            _cache.Remove("Article_" + article.ArticleID);

            return RedirectToAction("Desk");
        }

        // Delete POST
        [Authorize(Roles = "Writer,Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query =
                    "DELETE FROM Articles WHERE ArticleID = @id AND (@admin = 1 OR AuthorName = @owner)";

                SqlCommand cmd = new SqlCommand(query, con);
                AddOwner(cmd);
                cmd.Parameters.AddWithValue("@id", id);

                con.Open();

                int rows = cmd.ExecuteNonQuery();

                if (rows == 0)
                {
                    return NotFound();
                }
            }

            _cache.Remove("Article_" + id);

            return RedirectToAction("Desk");
        }

        // SEO Friendly Category Route
        [HttpGet("/articles/{year:int}/{slug}")]
        public IActionResult Category(int year, string slug)
        {
            List<Article> articles = new List<Article>();

            string category = slug.ToLower() == "tech"
                ? "Technology"
                : slug.Replace("-", " ");

            if (year < 1753 || year >= 9999) return NotFound();
            ViewData["Title"] = $"{category} articles in {year}";
            DateTime startDate = new DateTime(year, 1, 1);
            DateTime endDate = startDate.AddYears(1);

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = @"
                    SELECT * FROM Articles
                    WHERE Category = @Category
                    AND CreatedDate >= @StartDate
                    AND CreatedDate < @EndDate
                    ORDER BY CreatedDate DESC";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@Category", category);
                cmd.Parameters.AddWithValue("@StartDate", startDate);
                cmd.Parameters.AddWithValue("@EndDate", endDate);

                con.Open();

                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    articles.Add(ArticleRepository.ReadArticle(reader));
                }
            }

            return View("Index", articles);
        }

    }
}
