using Pazhoheshyar.Web.Models;

namespace Pazhoheshyar.Web.ViewModels;

public sealed class AccountPageViewModel
{
  public string ActiveTab { get; set; } = "login";
  public LoginRequest Login { get; set; } = new();
  public RegisterRequest Register { get; set; } = new();
  public List<string> LoginErrors { get; set; } = [];
  public List<string> RegisterErrors { get; set; } = [];
  public string? ReturnUrl { get; set; }
}

public sealed class ArticleFormViewModel
{
  public int? Id { get; set; }
  public string Title { get; set; } = string.Empty;
  public string Authors { get; set; } = string.Empty;
  public int? PublishYear { get; set; } = DateTime.UtcNow.Year;
  public int? CategoryId { get; set; }
  public string? Doi { get; set; }
  public string? ExternalUrl { get; set; }
  public string? ExistingFileName { get; set; }
}

public sealed class DashboardPageViewModel
{
  public required DashboardStatsDto Stats { get; set; }
  public required PagedResult<ArticleListItemDto> Articles { get; set; }
  public IReadOnlyList<CategorySummaryDto> Categories { get; set; } = [];
  public ArticleFilterQuery Filter { get; set; } = new();
  public ArticleFormViewModel ArticleForm { get; set; } = new();
  public bool OpenArticleModal { get; set; }
  public string ModalMode { get; set; } = "create";
  public List<string> ModalErrors { get; set; } = [];
}

public sealed class SharedArticlesPageViewModel
{
  public required PagedResult<ArticleListItemDto> Articles { get; set; }
  public IReadOnlyList<CategorySummaryDto> Categories { get; set; } = [];
  public ArticleFilterQuery Filter { get; set; } = new();
}

public sealed class ArticleDetailsPageViewModel
{
  public required ArticleDetailsDto Details { get; set; }
  public SaveSummaryRequest SummaryForm { get; set; } = new();
  public ShareArticleRequest ShareForm { get; set; } = new();
  public NoteRequest NoteForm { get; set; } = new();
  public CommentRequest CommentForm { get; set; } = new();
  public List<string> SummaryErrors { get; set; } = [];
  public List<string> ShareErrors { get; set; } = [];
  public List<string> NoteErrors { get; set; } = [];
  public List<string> CommentErrors { get; set; } = [];
}

public sealed class AdminPageViewModel
{
  public string ActiveTab { get; set; } = "reports";
  public required AdminReportsDto Reports { get; set; }
  public IReadOnlyList<UserSummaryDto> Users { get; set; } = [];
  public IReadOnlyList<CategorySummaryDto> Categories { get; set; } = [];
  public IReadOnlyList<ArticleListItemDto> Articles { get; set; } = [];
  public CategoryRequest CategoryForm { get; set; } = new();
  public int? EditingCategoryId { get; set; }
  public List<string> CategoryErrors { get; set; } = [];
}