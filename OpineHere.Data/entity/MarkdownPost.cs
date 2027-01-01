using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
namespace OpineHere.Data.entity;

[Table("MarkdownPost")]
public class MarkdownPost
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The raw Markdown text content.
    /// </summary>
    public string Content { get; set; } = string.Empty;
    [MinLength(3)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Unique identifier for a registered user. Null if using a Pen Name.
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// A custom display name for the author. Null if using a UserId.
    /// </summary>
    [DisplayName("Pen Name")]
    public string? PenName { get; set; }

    [DisplayName("Publish Date")]
    public DateTimeOffset PostDate { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset LastUpdate { get; set; } = DateTimeOffset.UtcNow;
}