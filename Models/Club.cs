namespace ChessMess.Models;
public sealed class Club { public int Id { get; } public string Name { get; set; } public Club(int id, string name) { Id = id; Name = name; } public override string ToString() => $"{Id}: {Name}"; }
