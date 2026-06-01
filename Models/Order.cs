using KULSHI.Models;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Order
{
    public enum OrderStatus
    {
        Pending = 1,
        Processing = 2,
        Shipped = 3,
        Delivered = 4,
        Cancelled = 5
    }
    [Key]
    public int Id { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.Now;


    public string UserId { get; set; } = string.Empty;

    [ForeignKey("UserId")]
    public IdentityUser User { get; set; } = null!;


    public int GovernorateId { get; set; }
    public Governorate Governorate { get; set; } = null!;

    public int AreaId { get; set; }
    public Area Area { get; set; } = null!;

    [Required]
    [MaxLength(150)]
    public string StreetName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? LocationDescription { get; set; }


    [Column(TypeName = "decimal(18,2)")]
    public decimal SubTotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DeliveryFee { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

   
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string PaymentMethod { get; set; } = "Cash";

   
    public enum PaymentStatus
    {
        Unpaid = 1,
        Paid = 2,
        Failed = 3
    }

    public PaymentStatus PaymentState { get; set; } = PaymentStatus.Unpaid;


    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

}
//    Add-Migration
//   Update-Database