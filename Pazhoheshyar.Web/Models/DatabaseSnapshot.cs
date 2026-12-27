namespace Pazhoheshyar.Web.Models;

public class DatabaseSnapshot
{
  public List<User> Users { get; set; } = new();
  public List<Category> Categories { get; set; } = new();
  public List<Article> Articles { get; set; } = new();
  public List<Summary> Summaries { get; set; } = new();
  public List<ArticleShare> ArticleShares { get; set; } = new();
  public List<PersonalNote> PersonalNotes { get; set; } = new();
  public List<Comment> Comments { get; set; } = new();
}