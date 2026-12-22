using System.ComponentModel.DataAnnotations;

namespace Main.Models;

public record OutboxOrderDto([Required] string Id, string Product, int Quantity);
