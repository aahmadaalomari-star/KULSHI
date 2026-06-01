using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

public class EditProfileVM
{
    [Required]
    public string UserName { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [RegularExpression(@"^07[7-9][0-9]{7}$",
        ErrorMessage = "Use a Jordanian number")]
    public string PhoneNumber { get; set; }
}