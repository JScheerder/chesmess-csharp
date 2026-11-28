using ChessMess.Models;

namespace ChessMess.Services;

internal sealed class TournamentState
{
    public List<Club> Clubs { get; } = new();
    public List<Participant> Participants { get; } = new();
    public List<RoundResult> RoundResults { get; } = new();
    public List<RoundGame> RoundGames { get; } = new();
    public int NextClubId { get; set; } = 1;
    public int NextParticipantId { get; set; } = 1;

    public int LastGeneratedRound => RoundGames.Count == 0 ? 0 : RoundGames.Max(game => game.Round);

    public IReadOnlyList<RoundGame> GamesInRound(int round) =>
        RoundGames.Where(game => game.Round == round).ToList();

    public void Replace(List<Club> clubs, List<Participant> participants, List<RoundResult> results, List<RoundGame> games)
    {
        Clubs.Clear();
        Clubs.AddRange(clubs);
        Participants.Clear();
        Participants.AddRange(participants);
        RoundResults.Clear();
        RoundResults.AddRange(results);
        RoundGames.Clear();
        RoundGames.AddRange(games);
        NextClubId = Clubs.Select(club => club.Id).DefaultIfEmpty().Max() + 1;
        NextParticipantId = Participants.Select(participant => participant.Id).DefaultIfEmpty().Max() + 1;
    }
}
