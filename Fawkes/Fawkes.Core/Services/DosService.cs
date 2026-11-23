using Fawkes.Core.Exceptions;
using Fawkes.Core.Model;
using Fawkes.Core.Rules;
using Fawkes.Core.Abstractions;
using Microsoft.Extensions.Logging;

namespace Fawkes.Core.Services
{
    public interface IDosService
    {
        Task<IEnumerable<Match>> GetRoundMatchesAsync(int fixtureId, int roundNo, string userName);
        Task SetConfirmedSetScore(int fixtureId, int roundNo, int targetNo, int setNo, int? score, string userName);

        /// <summary>Replaces the athletes on a target in a round. Their order is kept; an empty list clears them.</summary>
        Task SetAthletesAsync(int fixtureId, int roundNo, int targetNo, IEnumerable<Athlete> athletes, string userName);
    }

    public class DosService(IFawkesDataStore dataStore, IRuleSetFactory ruleSetFactory, ILogger<DosService> logger) : IDosService
    {
        public async Task<IEnumerable<Match>> GetRoundMatchesAsync(int fixtureId, int roundNo, string userName)
        {
            await dataStore.EnsureReadAccessAsync(fixtureId, userName);

            var fixture = await dataStore.GetFixtureAsync(fixtureId);
            if (fixture == null)
                throw new NotFoundException($"Fixture {fixtureId} not found.", "FIXTURE_NOT_FOUND");

            var roundCount = await dataStore.GetRoundCountAsync(fixtureId);
            if (roundNo < 1 || roundNo > roundCount)
                throw new NotFoundException($"Round {roundNo} of fixture {fixtureId} not found; the fixture has {roundCount} rounds.", "ROUND_NOT_FOUND");

            var targets = await dataStore.GetTargetDataAsync(fixtureId, roundNo);

            var scoringRules = ruleSetFactory.GetScoringRuleSet(fixture.RuleSetKey);
            var scoresheets = targets.Select(scoringRules.EvaluateScoresheet).ToArray();


            var matchRules = ruleSetFactory.GetMatchPlayRuleSet(fixture.RuleSetKey);

            var matches = scoresheets.GroupBy(_ => (_.TargetNo + 1) / 2).Select(_ => matchRules.EvaluateMatch(_.ToArray())).ToArray();


            return matches;
        }

        public async Task SetConfirmedSetScore(int fixtureId, int roundNo, int targetNo, int setNo, int? score, string userName)
        {
            await dataStore.EnsureWriteAccessAsync(fixtureId, userName);

            var fixture = await dataStore.GetFixtureAsync(fixtureId)
                ?? throw new NotFoundException($"Fixture {fixtureId} not found.", "FIXTURE_NOT_FOUND");

            var maxSetScore = ruleSetFactory.GetScoringRuleSet(fixture.RuleSetKey).MaxSetScore;
            if (score < 0 || score > maxSetScore)
                throw new InvalidRequestException($"Set score must be between 0 and {maxSetScore} (was {score}).", "INVALID_SCORE");

            await dataStore.SaveSetScoreAsync(fixtureId, roundNo, targetNo, setNo, score);

            logger.LogInformation("User {UserName} set the confirmed score of set {SetNo} on target {TargetNo}, round {RoundNo} of fixture {FixtureId} to {Score}",
                userName, setNo, targetNo, roundNo, fixtureId, score);

        }

        public async Task SetAthletesAsync(int fixtureId, int roundNo, int targetNo, IEnumerable<Athlete> athletes, string userName)
        {
            await dataStore.EnsureWriteAccessAsync(fixtureId, userName);

            var list = (athletes ?? []).ToArray();

            if (list.Length > Athlete.MaxPerTarget)
                throw new InvalidRequestException($"At most {Athlete.MaxPerTarget} athletes can be recorded for a target (got {list.Length}).", "TOO_MANY_ATHLETES");

            if (list.Any(a => a == null || string.IsNullOrWhiteSpace(a.Surname)))
                throw new InvalidRequestException("Every athlete needs a surname.", "INVALID_ATHLETE");

            var normalised = list.Select(a => new Athlete
            {
                No = a.No,
                Surname = a.Surname.Trim(),
                FirstNames = (a.FirstNames ?? string.Empty).Trim()
            }).ToArray();

            await dataStore.SaveAthletesAsync(fixtureId, roundNo, targetNo, normalised);

            logger.LogInformation("User {UserName} recorded {AthleteCount} athletes on target {TargetNo}, round {RoundNo} of fixture {FixtureId}",
                userName, normalised.Length, targetNo, roundNo, fixtureId);
        }

    }




}
