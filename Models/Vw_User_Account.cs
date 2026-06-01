using KULSHI.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace KULSHI.Models
{
    public class Vw_User_Account
    {
        [Display(Name = "User Name")]
        public string? User_Name { get; set; }
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        [Display(Name = "User Name")]
        [Required(ErrorMessage = "Email is Required")]
        public string? User_Email { get; set; }
        [Required(ErrorMessage = "Phone Number is Required")]
        [Phone(ErrorMessage = "Invalid Phone Number")]
        [Display(Name = "Phone Number")]
        [RegularExpression(@"^07[789]\d{7}$", ErrorMessage = "Invalid Jordanian Phone Number")]
        public string? PhoneNumber { get; set; }
        [Display(Name = "User password")]
        [Required(ErrorMessage = "Password is Required")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }
        [Display(Name = "User Confirm password")]
        [Required(ErrorMessage = "Confirm Password is Required")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Password and Confirm Password do not match.")]
        public string? Confirm_Password { get; set; }

        

    
    }
}
