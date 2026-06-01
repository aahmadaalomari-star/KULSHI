using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace KULSHI.Models
{
    public class Governorate
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } 
        public virtual ICollection<Area> Areas { get; set; }
    }
}