using ChessMess.Models;
using ChessMess.Services;

int assertions = 0;
void Equal<T>(T expected, T actual, string label) { assertions++; if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{label}: expected {expected}, got {actual}"); }
void True(bool value, string label) { assertions++; if (!value) throw new Exception(label); }
void Throws<T>(Action action, string label) where T : Exception { assertions++; try { action(); } catch (T) { return; } throw new Exception($"{label}: expected {typeof(T).Name}"); }

var service = new TournamentService(); service.AddClub("Club");
for (int i = 1; i <= 4; i++) service.AddParticipant($"Player {i}", 1, 18, i);
var games = service.GenerateRound(1); Equal(6, games.Count, "four-seat round has six games");
service.RecordGameScore(1, 1, 1, 2, 1, 0); service.RecordGameScore(1, 1, 1, 3, .5, .5);
Equal(1.5, service.GetTotalScore(1), "score total"); Equal(2, service.GetPlayedGameCount(1), "played games");
Throws<ArgumentException>(() => service.RecordGameScore(1, 1, 1, 4, .25, .75), "invalid score");
Throws<InvalidOperationException>(() => service.GenerateRound(2), "round ordering/completion");
var path = Path.Combine(AppContext.BaseDirectory, "chesmess-test-" + Guid.NewGuid().ToString("N") + ".json");
try {
    service.SaveToFile(path); True(File.ReadAllText(path).TrimStart().StartsWith("{"), "JSON saved");
    var loaded = new TournamentService(); loaded.LoadFromFile(path); Equal(1, loaded.ClubCount, "JSON clubs"); Equal(4, loaded.ParticipantCount, "JSON participants"); Equal(1.5, loaded.GetTotalScore(1), "JSON score"); Equal(6, loaded.GetRoundGames(1).Count, "JSON games");
    True(File.ReadAllText(path).Contains("\"category\": \"A\""), "category stored as string");
} finally { if (File.Exists(path)) File.Delete(path); }
var legacy = Path.Combine(AppContext.BaseDirectory, "chesmess-legacy-" + Guid.NewGuid().ToString("N") + ".txt");
try { File.WriteAllText(legacy, "clubs\n1;Club;Name\nparticipants\n1;Anna;1;2;7\nresults\n1;1;2.0\n"); var loaded = new TournamentService(); loaded.LoadFromFile(legacy); Equal(1, loaded.ClubCount, "legacy club"); Equal("Club;Name", loaded.Clubs[0].Name, "legacy club delimiter compatibility"); Equal(15, loaded.Participants[0].Age, "legacy numeric category"); Equal(2.0, loaded.GetTotalScore(1), "legacy result"); }
finally { if (File.Exists(legacy)) File.Delete(legacy); }
Equal(Category.B, CategoryExtensions.FromAge(16), "age category"); Throws<ArgumentException>(() => CategoryExtensions.FromAge(19), "age bounds");
var tie = new TournamentService(); tie.AddClub("North"); tie.AddClub("South"); tie.AddParticipant("A", 1, 18, 1); tie.AddParticipant("B", 1, 18, 2); tie.AddParticipant("C", 2, 18, 3); tie.GenerateRound(1); tie.RecordGameScore(1,1,1,2,1,0); tie.RecordGameScore(1,1,1,3,.5,.5); tie.RecordGameScore(1,1,2,3,1,0);
Equal(2, tie.CurrentClubStandings().Count, "club standings"); Equal("North", tie.CurrentClubStandings()[0].Name, "club standings rank"); double beforeEdit = tie.GetTotalScore(1); tie.EditGameScore(1, 1, 1, 2, 0, 1); Equal(beforeEdit - 1, tie.GetTotalScore(1), "edited result recalculates total");
var numericCategory = Path.Combine(AppContext.BaseDirectory, "chesmess-old-category-" + Guid.NewGuid().ToString("N") + ".json");
try { File.WriteAllText(numericCategory, "{\"clubs\":[{\"id\":1,\"name\":\"Club\"}],\"participants\":[{\"id\":1,\"name\":\"Alice\",\"clubId\":1,\"category\":2,\"number\":7}],\"results\":[],\"games\":[]}"); var old = new TournamentService(); old.LoadFromFile(numericCategory); Equal(15, old.Participants[0].Age, "older numeric JSON category"); Equal(Category.B, old.Participants[0].Category, "older JSON category mapping"); }
finally { if (File.Exists(numericCategory)) File.Delete(numericCategory); }
var remainder = new TournamentService(); remainder.AddClub("C"); for (int i=0;i<9;i++) remainder.AddParticipant("P"+i,1,10,i); Equal(3, remainder.GeneratePairings(1).Count, "pairing group count"); Equal(4, remainder.GeneratePairings(1)[1].Count, "balanced group");
var tournament = new TournamentService(); tournament.AddClub("C"); for (int i=1;i<=22;i++) tournament.AddParticipant("P"+i,1,10,i);
var firstRound = tournament.GenerateRound(1); Equal(36, firstRound.Count, "22-player game count"); Equal(6, firstRound.Select(g=>g.TableNumber).Distinct().Count(), "22-player table count"); Equal(3, firstRound.Count(g=>g.TableNumber==6 && g.ParticipantOneId>0 && g.ParticipantTwoId>0), "three-player last table"); Equal(1.0, tournament.GetTotalScore(21), "bye points");
Throws<InvalidOperationException>(() => tournament.UpdateParticipant(1,"Changed",1,10,1), "roster locked after first round");
for (int round=1;round<=4;round++) { foreach(var g in tournament.GetRoundGames(round).Where(g=>!g.IsComplete)) tournament.RecordGameScore(round,g.TableNumber,g.ParticipantOneId,g.ParticipantTwoId,.5,.5); True(tournament.IsRoundComplete(round), $"round {round} completes"); if(round<4)tournament.GenerateRound(round+1); }
Equal(12, tournament.GetPlayedGameCount(1), "12 games after four rounds"); Throws<ArgumentException>(() => tournament.GenerateRound(5), "tournament limited to four rounds");
Console.WriteLine($"All {assertions} core tournament assertions passed.");


