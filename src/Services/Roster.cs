using ChessMess.Models;

namespace ChessMess.Services;

internal sealed class Roster
{
    private readonly TournamentState state;

    public Roster(TournamentState state) => this.state = state;

    public void AddClub(string name) =>
        state.Clubs.Add(new Club(state.NextClubId++, RequireName(name, "Club name")));

    public void UpdateClub(int id, string name)
    {
        var club = FindClub(id) ?? throw new ArgumentException($"Club not found: {id}");
        club.Name = RequireName(name, "Club name");
    }

    public void RemoveClub(int id)
    {
        if (state.Participants.Any(participant => participant.ClubId == id))
            throw new InvalidOperationException("Cannot delete a club that has participants.");

        if (state.Clubs.RemoveAll(club => club.Id == id) != 1)
            throw new ArgumentException($"Club not found: {id}");
    }

    public void AddParticipant(string name, int clubId, int age, int number)
    {
        RequireRosterEditable();
        RequireClub(clubId);
        _ = CategoryExtensions.FromAge(age);
        state.Participants.Add(new Participant(state.NextParticipantId++, RequireName(name, "Participant name"), clubId, age, number));
    }

    public void UpdateParticipant(int id, string name, int clubId, int age, int number)
    {
        RequireRosterEditable();
        var participant = FindParticipant(id) ?? throw new ArgumentException($"Participant not found: {id}");
        RequireClub(clubId);
        _ = CategoryExtensions.FromAge(age);
        participant.Name = RequireName(name, "Participant name");
        participant.ClubId = clubId;
        participant.Age = age;
        participant.Number = number;
    }

    public void RemoveParticipant(int id)
    {
        RequireRosterEditable();
        if (state.Participants.RemoveAll(participant => participant.Id == id) == 0)
            throw new ArgumentException($"Participant not found: {id}");

        state.RoundResults.RemoveAll(result => result.ParticipantId == id);
        state.RoundGames.RemoveAll(game => game.ParticipantOneId == id || game.ParticipantTwoId == id);
    }

    private void RequireRosterEditable()
    {
        if (state.RoundGames.Count > 0)
            throw new InvalidOperationException("The participant list cannot be changed after a round has been generated.");
    }

    private void RequireClub(int id)
    {
        if (FindClub(id) is null)
            throw new ArgumentException($"Club not found: {id}");
    }

    private Club? FindClub(int id) => state.Clubs.FirstOrDefault(club => club.Id == id);

    private Participant? FindParticipant(int id) => state.Participants.FirstOrDefault(participant => participant.Id == id);

    private static string RequireName(string name, string field) =>
        string.IsNullOrWhiteSpace(name) ? throw new ArgumentException($"{field} cannot be empty.") : name.Trim();
}
