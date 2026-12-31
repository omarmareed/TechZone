using System.Net;
using System.Net.Mail;
using TechZone.Data;
using TechZone.Models;
namespace TechZone.Services;

public class Notifications(ShopDb db, IConfiguration config)
{
    // Save the message in the same transaction as its order event.
    public void Queue(Order order)
    {
        var user = db.Users.Find(order.ShopperId)!;
        var address = user.Email!;
        var enabled = config.GetValue<bool>("Mail:Enabled") && !address.EndsWith(".test", StringComparison.OrdinalIgnoreCase);
        var state = order.Status == Stage.Pending ? "Confirmed" : order.Status.ToString();
        var lines = order.Items.Select(i => $"{i.Name}  x {i.Quantity}    {i.UnitPrice * i.Quantity:C}");
        db.Notices.Add(new Notice
        {
            Owner = user.Id,
            Destination = address,
            Created = DateTime.Now,
            Next = DateTime.UtcNow,
            Subject = $"TechZone · Order #{order.Id} · {state}",
            Body = $"Hello {user.FullName},\n\nOrder #{order.Id} · {state}\n\n" + string.Join("\n", lines) +
                $"\n\nOrder total: {order.Total:C}\n" + (order.Status == Stage.Cancelled ? "Inventory restored. " : "") +
                "Simulated payment only. No real charge.\n\nTechZone",
            State = enabled ? "Queued" : "Local preview"
        });
    }
}

// Delivery never blocks checkout. Temporary failures retry twice.
public class MailWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<MailWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (!config.GetValue<bool>("Mail:Enabled")) return;
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
                var now = DateTime.UtcNow;
                var pending = db.Notices.Where(n => n.State == "Queued" && n.Next <= now).OrderBy(n => n.Id).Take(8).ToList();
                foreach (var n in pending)
                {
                    try
                    {
                        var host = config["Mail:Host"] ?? throw new InvalidOperationException();
                        var port = config.GetValue("Mail:Port", 587);
                        var local = host == "127.0.0.1" || host == "localhost";
                        using var sender = new SmtpClient(host, port) { EnableSsl = !local || config.GetValue("Mail:StartTls", true) };
                        if (!string.IsNullOrWhiteSpace(config["Mail:User"]))
                            sender.Credentials = new NetworkCredential(config["Mail:User"], config["Mail:Password"]);
                        using var message = new MailMessage(config["Mail:From"]!, n.Destination, n.Subject, n.Body);
                        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
                        timeout.CancelAfter(TimeSpan.FromSeconds(20));
                        await sender.SendMailAsync(message, timeout.Token);
                        n.State = "Sent to SMTP";
                    }
                    catch (Exception ex) when (!stop.IsCancellationRequested)
                    {
                        n.Attempts++;
                        n.Next = DateTime.UtcNow.AddMinutes(n.Attempts);
                        if (n.Attempts >= 3) n.State = "Delivery failed";
                        log.LogWarning("Delivery issue for notification {Id}: {Type}", n.Id, ex.GetType().Name);
                    }
                    await db.SaveChangesAsync(stop);
                }
            }
            catch (Exception ex) when (!stop.IsCancellationRequested) { log.LogWarning("Outbox error: {Type}", ex.GetType().Name); }
            await Task.Delay(3000, stop);
        }
    }
}
