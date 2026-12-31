using Microsoft.EntityFrameworkCore;
namespace TechZone.Data;

// EnsureCreated does not add tables to an existing installation.
// Only add the three new tables. No existing data is overwritten.
public static class Upgrade
{
    public static void Apply(ShopDb db)
    {
        using var tx = db.Database.BeginTransaction();
        db.Database.ExecuteSqlRaw("""
    CREATE TABLE IF NOT EXISTS Reviews(
        Id INTEGER PRIMARY KEY AUTOINCREMENT, Owner TEXT NOT NULL, ProductId INTEGER NOT NULL,
        Author TEXT NOT NULL, Rating INTEGER NOT NULL, Comment TEXT NOT NULL, Updated TEXT NOT NULL);
    CREATE UNIQUE INDEX IF NOT EXISTS IX_Reviews_Owner_ProductId ON Reviews(Owner,ProductId);
    CREATE TABLE IF NOT EXISTS Exchanges(
        Id INTEGER PRIMARY KEY AUTOINCREMENT, Owner TEXT NOT NULL, Question TEXT NOT NULL,
        Answer TEXT NOT NULL, ProductIds TEXT NOT NULL, Language TEXT NOT NULL, Feature TEXT,
        Intent TEXT NOT NULL, Created TEXT NOT NULL);
    CREATE INDEX IF NOT EXISTS IX_Exchanges_Owner ON Exchanges(Owner,Id);
    CREATE TABLE IF NOT EXISTS Notices(
        Id INTEGER PRIMARY KEY AUTOINCREMENT, Owner TEXT NOT NULL, Destination TEXT NOT NULL,
        Subject TEXT NOT NULL, Body TEXT NOT NULL, Created TEXT NOT NULL, State TEXT NOT NULL,
        Attempts INTEGER NOT NULL, Next TEXT NOT NULL);
    """);
        tx.Commit();
    }
}
