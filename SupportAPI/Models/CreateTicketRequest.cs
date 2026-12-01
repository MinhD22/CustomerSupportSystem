
namespace SupportAPI.Models;

public class CreateTicketRequest
{
    public int UserId { get; set; }

    public string Content { get; set; } = string.Empty;

    public string Priority { get; set; } = "Medium";
}
