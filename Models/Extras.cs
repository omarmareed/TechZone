namespace TechZone.Models;
public class Review
{
    public int Id { get; set; }
    public string Owner { get; set; } = "";
    public int ProductId { get; set; }
    public string Author { get; set; } = "";
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public DateTime Updated { get; set; }
}
public class Exchange
{
    public int Id { get; set; }
    public string Owner { get; set; } = "";
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
    public string ProductIds { get; set; } = "";
    public string Language { get; set; } = "";
    public string? Feature { get; set; }
    public string Intent { get; set; } = "";
    public DateTime Created { get; set; }
}
public class Notice
{
    public int Id { get; set; }
    public string Owner { get; set; } = "";
    public string Destination { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime Created { get; set; }
    public string State { get; set; } = "";
    public int Attempts { get; set; }
    public DateTime Next { get; set; }
}
