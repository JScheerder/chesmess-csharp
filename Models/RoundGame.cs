namespace ChessMess.Models;
public sealed record RoundGame(int Round, int TableNumber, int ParticipantOneId, int ParticipantTwoId, double? ScoreOne, double? ScoreTwo) { public bool IsComplete => ScoreOne.HasValue && ScoreTwo.HasValue; }
