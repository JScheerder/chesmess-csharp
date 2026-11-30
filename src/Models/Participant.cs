namespace ChessMess.Models;

public sealed class Participant
{
    public int Id { get; }
    public string Name { get; set; }
    public int ClubId { get; set; }
    public int Age { get; set; }
    public double TotalScore { get; set; }

    public Category Category => CategoryExtensions.FromAge(Age);

    public Participant(int id, string name, int clubId, int age)
    {
        _ = CategoryExtensions.FromAge(age);
        Id = id;
        Name = name;
        ClubId = clubId;
        Age = age;
    }

    public override string ToString() => $"#{Id} {Name} (club:{ClubId}, cat:{Category}, score:{TotalScore})";
}
