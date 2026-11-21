namespace ChessMess.Models;
public enum Category { A, B, C, D, E }
public static class CategoryExtensions
{
    public static Category FromAge(int age) => age switch { < 0 or > 18 => throw new ArgumentException("Age must be between 0 and 18."), >= 17 => Category.A, >= 15 => Category.B, >= 13 => Category.C, >= 11 => Category.D, _ => Category.E };
    public static int RepresentativeAge(int category) => category switch { 1 => 17, 2 => 15, 3 => 13, 4 => 11, 5 => 10, _ => throw new ArgumentException($"Unknown legacy category: {category}") };
}
