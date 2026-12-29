using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace OpineHere.mvc.Models;

public class MarkdownPostDto
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public string RawContent { get; set; }
    [MinLength(3)]
    public string Title { get; set; }

    public Guid? UserId { get; set; }

    [DisplayName("Author")]
    [MinLength(1)]
    [Required(ErrorMessage = "Author or Pen Name is required")]
    public string? AuthorName { get; set; }

    public DateTimeOffset PostDate { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset LastUpdate { get; set; } = DateTimeOffset.UtcNow;
    public int Score { get; set; } = 0;
    public bool hasUserVoted { get; set; } = false;
}