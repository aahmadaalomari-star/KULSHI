namespace KULSHI.Models
{
    public class UserRoleVM
    {
        public string UserId { get; set; }
        public string UserEmail { get; set; }
        public List<RoleCheckboxVM> Roles { get; set; } = new();

    }

}
