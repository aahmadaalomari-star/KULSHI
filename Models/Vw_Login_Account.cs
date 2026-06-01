using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace KULSHI.Models
{
    public class Vw_Login_Account 
    {

        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        [Display(Name = "User Name")]
        [Required(ErrorMessage = "Email is Required")]
        public string? User_Email { get; set; }

        [Display(Name = "User password")]
        [Required(ErrorMessage = "Password is Required")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }
    }
}
