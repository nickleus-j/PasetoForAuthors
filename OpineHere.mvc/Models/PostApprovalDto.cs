namespace OpineHere.mvc.Models;

public class PostApprovalDto
{
    public Guid PostId { get; set; }
    public string UserName { get; set; }
    public bool IsApproved { get; set; }
}