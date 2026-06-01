using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
namespace KULSHI.Models
{
   
    public class CartItem
    {
       
        [Key]
        public int Id { get; set; }

        public string UserId { get; set; } 
        [ForeignKey("UserId")]
        public virtual IdentityUser User { get; set; }

        public int ProductVariantId { get; set; } 
        [ForeignKey("ProductVariantId")]
        public virtual ProductVariant ProductVariant { get; set; }

        public int Quantity { get; set; } 
    }
}
