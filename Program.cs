using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

public interface IPriceRule
{
    double Apply(double subtotal);
}
public class NoDiscountRule:IPriceRule
{
    public double Apply(double subtotal) => subtotal;
}
public class PercentDiscountRule : IPriceRule
{
    private double percent;

    public PercentDiscountRule(double percent)
        { this.percent = percent; }
    public double Apply(double subtotal)
    {
        return subtotal - (subtotal * percent / 100);
    }
}
public class FixedDiscountRule : IPriceRule
{
    private double amount;

    public FixedDiscountRule(double amount)
        { this.amount = amount; }

    public double Apply(double subtotal)
    {
       double result=subtotal - amount;
        return result<0 ? 0 : result;
    }
}
public class LoyalCustomerRule : IPriceRule
{
    public double Apply(double subtotal)
    {
        return subtotal >= 300 ? subtotal * 0.88 : subtotal;
    }
}
public class PriceRuleEngine
{
    private readonly List<IPriceRule> rules;

    public PriceRuleEngine(List<IPriceRule>rules)
    {
        this.rules = rules;
    }
    public double ApplyAll(double subtotal)
    {
        double result = subtotal;

        foreach(var rule in rules)
        {
            result += rule.Apply(result);
        }
        return result;
    }
}
public class Customer
{
    public string Name { get; set; }
    public string Address { get; set; }
    public string Email { get; set; }

    public Customer(string name, string address, string email   )
    {
        Name = name;
        Address = address;
        Email = email;
    }
}
public class OrderItem
{
    public string ProductName { get; set; }
    public double UnitPrice { get; set; }
    public int Quantity { get; set; }

    public OrderItem(string productName, double unitPrice, int quantity )
    {
        if(string.IsNullOrWhiteSpace(productName))
        {
            throw new ArgumentException("Invalid name");
        }
        if (unitPrice < 0)
        {
            throw new ArgumentException("Invalid price");
        }
        if (quantity<=0)
        {
            throw new ArgumentException("Invalid quantity");
        }
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }
    public double Total() => UnitPrice * Quantity;
}
public class Order
{
    private readonly List<OrderItem> items = new List<OrderItem>();

    public Customer Customer { get; set; }
    public IReadOnlyList<OrderItem> Items => items;
    public DateTime CreatedAt { get; set; }
    public Order(Customer customer, DateTime date)
    {
        Customer = customer;
        CreatedAt = date;
    }
    public void AddItem(OrderItem item)
    {
        items.Add(item);
    }
    public double SubTotal()
    {
        return Items.Sum(x => x.Total());
    }
}
public interface IDeliveryCostStrategy
{
    double Calculate(double subtotal);
}
public class StandartDelivery : IDeliveryCostStrategy
{
    public double Calculate(double subtotal) => 7;
    
}
public class ExpressDelivery : IDeliveryCostStrategy
{
    public double Calculate(double subtotal) => 15;
   
}
public class FreeDeliveryOver100 : IDeliveryCostStrategy
{
    public double Calculate(double subtotal)
    {
        return subtotal > 100 ? 0 : 8;
    }
}
public interface IPriceFormatter
{
    string Format(double price);
}
public class NormalFormatter : IPriceFormatter
{
    public string Format(double price) => price.ToString("F2");
    
    
}
public class BGNFormatter : IPriceFormatter
{
    public string Format(double price)
    {
        return $"{price:F2} lv";
    }
}
public class EuroFormatter : IPriceFormatter
{
    public string Format(double price)
    {
        var Euro = price / 1.95;
        return $"€{Euro:F2}";
    }
}
public interface IConfirmationSender
{
    void Send(Customer customer, string message);
}
public class EmailConfirmationSender : IConfirmationSender
{
    public void Send(Customer customer, string message)
    {
        Console.WriteLine($"[EMAIL] {customer.Email} -> {message}");
    }
}
public class ConsoleConfirmationSender : IConfirmationSender
{
    public void Send(Customer customer, string message)
    {
        Console.WriteLine($"[CONSOLE] {customer.Name} -> {message}");
    }
}
public class OrderProcessor
{
    private readonly PriceRuleEngine ruleEngine; 
    private readonly IDeliveryCostStrategy delivery; 
    private readonly IPriceFormatter formatter; 
    private readonly IConfirmationSender sender;
    public event Action<Order>? OrderProcessed;

    public OrderProcessor (PriceRuleEngine ruleEngine, IDeliveryCostStrategy delivery, IPriceFormatter formatter, IConfirmationSender sender)
    {
        this.ruleEngine = ruleEngine;
        this.delivery = delivery;
        this.formatter = formatter;
        this.sender = sender;
    }
    public void Process(Order order)
    {
        var subtotal = order.SubTotal();
        var afterDiscount = ruleEngine.ApplyAll(subtotal);
        var deliveryCost=delivery.Calculate(afterDiscount);
        var finalTotal = afterDiscount + deliveryCost;
        var formatted=formatter.Format(finalTotal);

        sender.Send(order.Customer, $"Final price: {formatted}");
        RaiseOrderProcessed(order);

    }
    private void RaiseOrderProcessed(Order order) 
    {
        OrderProcessed?.Invoke(order);
    }
}
public class Logger 
{ 
    public void Log(Order order) 
     { 
        Console.WriteLine($"[LOG] Customer: {order.Customer.Name} | Items: {order.Items.Count} | Date: {order.CreatedAt:yyyy-MM-dd} | Subtotal: {order.SubTotal():F2}"); 
    } 
}
public class Program
{
    static void Main()
    {
        var customer = new Customer("Ivan", "Bulgaria", "ivan@mail.com"); 
        
        var order = new Order(customer, DateTime.Now); 
        
        order.AddItem(new OrderItem("Laptop", 1000, 1)); 
        order.AddItem(new OrderItem("Mouse", 50, 2)); 
        order.AddItem(new OrderItem("Keyboard", 80, 1)); 
        
        var rules = new List<IPriceRule> 
        { 
            new PercentDiscountRule(10), 
            new LoyalCustomerRule(), 
            new FixedDiscountRule(20) 
        }; 
        var engine = new PriceRuleEngine(rules); 
        
        var processor = new OrderProcessor(engine, new StandartDelivery(), new BGNFormatter(), new EmailConfirmationSender()); var logger = new Logger(); processor.OrderProcessed += logger.Log; processor.Process(order);
    }
}
   