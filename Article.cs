using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace BlogEngine.Models
{
    public class Article
    {
        public int ArticleID { get; set; }

        [Required, StringLength(200, MinimumLength = 5)]
        public string Title { get; set; } = string.Empty;

        [Required, MinLength(50)]
        public string Content { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Category { get; set; } = string.Empty;

        public string Slug
        {
            get
            {
                var slug = Regex.Replace(Title.ToLowerInvariant(), @"[^\p{L}\p{Nd}]+", "-").Trim('-');
                return slug.Length == 0 ? "article" : slug;
            }
        }

        public string? AuthorName { get; set; }
        public int Views { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}