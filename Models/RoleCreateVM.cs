using System.ComponentModel.DataAnnotations;

namespace KULSHI.Models
{
    public class RoleCreateVM
    {
        [Required(ErrorMessage = "Role Name is required")]
        [Display(Name = "Role Name")]
        [StringLength(20, ErrorMessage = "Role Name cannot exceed 20 characters.")]
        public string Role_Name { get; set; }
    }
}
