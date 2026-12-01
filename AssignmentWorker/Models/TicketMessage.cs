
namespace AssignmentWorker.Models;

public class TicketMessage
{
    public int TicketId { get; set; }

    public int UserId { get; set; }

    public string Content { get; set; } = string.Empty;

    public string Priority { get; set; } = "Medium";

    public string Status { get; set; } = "New";

    public DateTime CreatedAt { get; set; }
}
