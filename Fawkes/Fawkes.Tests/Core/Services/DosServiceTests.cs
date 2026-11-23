using Fawkes.Core.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Fawkes.Core.Exceptions;
using Fawkes.Core.Rules;
using Fawkes.Core.Abstractions;
using NSubstitute;

namespace Fawkes.Core.Services
{
    [TestFixture]
    public class DosServiceTests
    {
        private const int FixtureId = 5;
        private const string User = "dos@example.org";

        private IFawkesDataStore dataStore;
        private DosService dosService;
        private FakeLogger<DosService> logger;

        [SetUp]
        public void Setup()
        {
            dataStore = Substitute.For<IFawkesDataStore>();
            dataStore.FixtureExistsAsync(Arg.Any<int>()).Returns(true);
            logger = new FakeLogger<DosService>();
            dosService = new DosService(dataStore, new RuleSetFactory(), logger);
        }

        [Test]
        public void GetRoundMatchesRequiresReadAccess()
        {
            Assert.ThrowsAsync<AccessDeniedException>(() => dosService.GetRoundMatchesAsync(FixtureId, 1, User));
        }

        [Test]
        public void GetRoundMatchesFailsForMissingFixture()
        {
            dataStore.CheckReadAccessToFixtureAsync(FixtureId, User).Returns(true);

            Assert.ThrowsAsync<NotFoundException>(() => dosService.GetRoundMatchesAsync(FixtureId, 1, User));
        }

        [Test]
        public async Task GetRoundMatchesPairsNeighbouringTargets()
        {
            dataStore.CheckReadAccessToFixtureAsync(FixtureId, User).Returns(true);
            dataStore.GetFixtureAsync(FixtureId).Returns(new Fixture() { Id = FixtureId, RuleSetKey = RuleSetKeys.Default });
            dataStore.GetRoundCountAsync(FixtureId).Returns(3);
            dataStore.GetTargetDataAsync(FixtureId, (int?)1, null).Returns(Enumerable.Range(1, 4)
                .Select(targetNo => new TargetData() { RoundNo = 1, TargetNo = targetNo, TeamName = $"Team {targetNo}" })
                .ToArray());

            var matches = (await dosService.GetRoundMatchesAsync(FixtureId, 1, User)).ToList();

            Assert.That(matches, Has.Count.EqualTo(2));
            Assert.That(matches[0].Scoresheets.Select(s => s.TargetNo), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(matches[1].Scoresheets.Select(s => s.TargetNo), Is.EqualTo(new[] { 3, 4 }));
        }

        [Test]
        public async Task SetConfirmedSetScoreRequiresWriteAccess()
        {
            dataStore.CheckReadAccessToFixtureAsync(FixtureId, User).Returns(true);

            Assert.ThrowsAsync<AccessDeniedException>(() => dosService.SetConfirmedSetScore(FixtureId, 1, 2, 3, 54, User));
            await dataStore.DidNotReceiveWithAnyArgs().SaveSetScoreAsync(default, default, default, default, default);
        }

        [Test]
        public async Task SetConfirmedSetScoreSavesScore()
        {
            dataStore.CheckWriteAccessToFixtureAsync(FixtureId, User).Returns(true);
            dataStore.GetFixtureAsync(FixtureId).Returns(new Fixture() { Id = FixtureId, RuleSetKey = RuleSetKeys.Default });

            await dosService.SetConfirmedSetScore(FixtureId, 1, 2, 3, 54, User);

            await dataStore.Received(1).SaveSetScoreAsync(FixtureId, 1, 2, 3, 54);

            Assert.That(logger.LatestRecord.Level, Is.EqualTo(LogLevel.Information));
            Assert.That(logger.LatestRecord.Message, Does.Contain($"set {3} on target {2}, round {1} of fixture {FixtureId} to 54"));
        }

        [Test]
        public async Task SetAthletesRequiresWriteAccess()
        {
            dataStore.CheckReadAccessToFixtureAsync(FixtureId, User).Returns(true);

            Assert.ThrowsAsync<AccessDeniedException>(() => dosService.SetAthletesAsync(FixtureId, 1, 2, [new Athlete { No = 1, Surname = "A" }], User));
            await dataStore.DidNotReceiveWithAnyArgs().SaveAthletesAsync(default, default, default, default!);
        }

        [Test]
        public async Task SetAthletesSavesThemInTheGivenOrder()
        {
            dataStore.CheckWriteAccessToFixtureAsync(FixtureId, User).Returns(true);
            IEnumerable<Athlete>? saved = null;
            await dataStore.SaveAthletesAsync(FixtureId, 1, 2, Arg.Do<IEnumerable<Athlete>>(a => saved = a.ToArray()));

            await dosService.SetAthletesAsync(FixtureId, 1, 2,
            [
                new Athlete { No = 9, Surname = " Zander ", FirstNames = "Anna Maria" },
                new Athlete { No = 2, Surname = "Abel", FirstNames = null! },
                new Athlete { No = 5, Surname = "Mohr", FirstNames = "Cem" }
            ], User);

            Assert.That(saved!.Select(a => a.No), Is.EqualTo(new[] { 9, 2, 5 }));
            Assert.That(saved!.Select(a => a.Surname), Is.EqualTo(new[] { "Zander", "Abel", "Mohr" }));
            Assert.That(saved!.Select(a => a.FirstNames), Is.EqualTo(new[] { "Anna Maria", "", "Cem" }));
            Assert.That(logger.LatestRecord.Level, Is.EqualTo(LogLevel.Information));
        }

        [Test]
        public async Task SetAthletesWithEmptyListClearsThem()
        {
            dataStore.CheckWriteAccessToFixtureAsync(FixtureId, User).Returns(true);

            await dosService.SetAthletesAsync(FixtureId, 1, 2, [], User);

            await dataStore.Received(1).SaveAthletesAsync(FixtureId, 1, 2, Arg.Is<IEnumerable<Athlete>>(a => !a.Any()));
        }

        [Test]
        public async Task SetAthletesRejectsMoreThanThree()
        {
            dataStore.CheckWriteAccessToFixtureAsync(FixtureId, User).Returns(true);
            var athletes = Enumerable.Range(1, 4).Select(i => new Athlete { No = i, Surname = $"S{i}" }).ToArray();

            var exception = Assert.ThrowsAsync<InvalidRequestException>(() => dosService.SetAthletesAsync(FixtureId, 1, 2, athletes, User));

            Assert.That(exception!.Code, Is.EqualTo("TOO_MANY_ATHLETES"));
            await dataStore.DidNotReceiveWithAnyArgs().SaveAthletesAsync(default, default, default, default!);
        }

        [TestCase("")]
        [TestCase("  ")]
        [TestCase(null)]
        public async Task SetAthletesRequiresSurname(string? surname)
        {
            dataStore.CheckWriteAccessToFixtureAsync(FixtureId, User).Returns(true);

            var exception = Assert.ThrowsAsync<InvalidRequestException>(() => dosService.SetAthletesAsync(FixtureId, 1, 2, [new Athlete { No = 1, Surname = surname! }], User));

            Assert.That(exception!.Code, Is.EqualTo("INVALID_ATHLETE"));
            await dataStore.DidNotReceiveWithAnyArgs().SaveAthletesAsync(default, default, default, default!);
        }

        [Test]
        public async Task GetRoundMatchesIncludesAthletes()
        {
            dataStore.CheckReadAccessToFixtureAsync(FixtureId, User).Returns(true);
            dataStore.GetFixtureAsync(FixtureId).Returns(new Fixture() { Id = FixtureId, RuleSetKey = RuleSetKeys.Default });
            dataStore.GetRoundCountAsync(FixtureId).Returns(1);
            dataStore.GetTargetDataAsync(FixtureId, (int?)1, null).Returns(new[]
            {
                new TargetData() { RoundNo = 1, TargetNo = 1, TeamName = "A", Athletes = [new Athlete { No = 4, Surname = "Zander" }, new Athlete { No = 1, Surname = "Abel" }] },
                new TargetData() { RoundNo = 1, TargetNo = 2, TeamName = "B" }
            });

            var match = (await dosService.GetRoundMatchesAsync(FixtureId, 1, User)).Single();

            Assert.That(match.Scoresheets.First(s => s.TargetNo == 1).Athletes.Select(a => a.Surname), Is.EqualTo(new[] { "Zander", "Abel" }));
            Assert.That(match.Scoresheets.First(s => s.TargetNo == 2).Athletes, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(4)]
        [TestCase(-1)]
        public void GetRoundMatchesFailsForRoundOutsideMatchPlayChart(int roundNo)
        {
            dataStore.CheckReadAccessToFixtureAsync(FixtureId, User).Returns(true);
            dataStore.GetFixtureAsync(FixtureId).Returns(new Fixture() { Id = FixtureId, RuleSetKey = RuleSetKeys.Default });
            dataStore.GetRoundCountAsync(FixtureId).Returns(3);

            var exception = Assert.ThrowsAsync<NotFoundException>(() => dosService.GetRoundMatchesAsync(FixtureId, roundNo, User));

            Assert.That(exception!.Code, Is.EqualTo("ROUND_NOT_FOUND"));
        }

        [TestCase(-1)]
        [TestCase(61)]
        [TestCase(999)]
        public async Task SetConfirmedSetScoreRejectsScoreOutOfRange(int score)
        {
            dataStore.CheckWriteAccessToFixtureAsync(FixtureId, User).Returns(true);
            dataStore.GetFixtureAsync(FixtureId).Returns(new Fixture() { Id = FixtureId, RuleSetKey = RuleSetKeys.Default });

            var exception = Assert.ThrowsAsync<InvalidRequestException>(() => dosService.SetConfirmedSetScore(FixtureId, 1, 2, 3, score, User));

            Assert.That(exception!.Code, Is.EqualTo("INVALID_SCORE"));
            await dataStore.DidNotReceiveWithAnyArgs().SaveSetScoreAsync(default, default, default, default, default);
        }

        [TestCase(0)]
        [TestCase(60)]
        [TestCase(null)]
        public async Task SetConfirmedSetScoreAcceptsScoreInRange(int? score)
        {
            dataStore.CheckWriteAccessToFixtureAsync(FixtureId, User).Returns(true);
            dataStore.GetFixtureAsync(FixtureId).Returns(new Fixture() { Id = FixtureId, RuleSetKey = RuleSetKeys.Default });

            await dosService.SetConfirmedSetScore(FixtureId, 1, 2, 3, score, User);

            await dataStore.Received(1).SaveSetScoreAsync(FixtureId, 1, 2, 3, score);
        }
    }
}
