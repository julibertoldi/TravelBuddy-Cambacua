using System.ComponentModel.DataAnnotations;

namespace TravelBuddy.Users;

public class DeleteMyAccountDto
{
    [Required]
    public string Password { get; set; } = string.Empty;

    public bool ConfirmDeletion { get; set; }
}
