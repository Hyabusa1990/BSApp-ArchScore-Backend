using Fawkes.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;

namespace Fawkes.Api.Controllers
{
    [Authorize]
    [ApiController]
    public class DosController(IFixtureService fixtureService, IDosService dosService) : ControllerBase
    {


        /// <summary>
        /// Gets the current phase of the fixture.
        /// </summary>
        /// <param name="fixtureId">The id of the fixture.</param>
        /// <returns>The current phase of the fixture.</returns>
        /// <exception cref="NotImplementedException"></exception>

        [HttpGet("fixtures/{fixtureId}/phase")]
        public async Task<ActionResult<GetPhaseResponse>> GetPhase(int fixtureId)
        {
            if (User?.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(User.Identity.Name))
            {
                return Unauthorized();
            }

            var fixture = await fixtureService.GetFixtureAsync(fixtureId, User.Identity.Name);
            var roundCount = await fixtureService.GetRoundCountAsync(fixtureId, User.Identity.Name);
            return Ok(new GetPhaseResponse
            {
                FixtureId = fixture.Id,
                RoundNo = fixture.CurrentRoundNo,
                RoundCount = roundCount
            });
        }


        /// <summary>
        /// Sets the current phase of the fixture. The current phase controls which information is displayed and also where shots captured by the spotters are recorded.
        /// </summary>
        /// <param name="fixtureId">The id of the fixture.</param>
        /// <param name="request">The request containing the phase information to set.</param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        [HttpPut("fixtures/{fixtureId}/phase")]
        public async Task<ActionResult> SetPhase(int fixtureId, SetPhaseRequest request)
        {
            if (User?.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(User.Identity.Name))
            {
                return Unauthorized();
            }

            await fixtureService.SetPhaseAsync(fixtureId, request.RoundNo, User.Identity.Name);

            return NoContent();
        }


        /// <summary>
        /// Gets the details of a specific round in a fixture. This action retrieves information about the specified round.
        /// </summary>
        /// <param name="fixtureId">The id of the fixture.</param>
        /// <param name="roundNo">The number of the round to retrieve.</param>
        /// <returns>The details of the specified round.</returns>
        /// <exception cref="NotImplementedException"></exception>
        [HttpGet("fixtures/{fixtureId}/rounds/{roundNo}")]
        public async Task<ActionResult<GetRoundResponse>> GetRoundAsync(int fixtureId, int roundNo)
        {
            if (User?.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(User.Identity.Name))
            {
                return Unauthorized();
            }

            var matches = await dosService.GetRoundMatchesAsync(fixtureId, roundNo, User.Identity.Name);
            var roundCount = await fixtureService.GetRoundCountAsync(fixtureId, User.Identity.Name);

            return new GetRoundResponse()
            {
                FixtureId = fixtureId,
                RoundNo = roundNo,
                RoundCount = roundCount,
                Targets = matches.SelectMany(_ => _.Scoresheets).Select(_ => new TargetInformation() 
                { 
                    TargetNo = _.TargetNo,
                    TeamName = _.TeamName,
                    SetScores = _.Sets.Select(_ => _.IsConfirmed ? _.Score : null).ToArray(),
                    TotalSetPoints = _.SetPoints,
                    Athletes = AthleteData.From(_.Athletes)
                }).ToArray()
            };
        }


        /// <summary>
        /// Records the athletes shooting on a target in a round, replacing any athletes recorded before. The order of the athletes is kept.
        /// </summary>
        /// <param name="fixtureId">The id of the fixture.</param>
        /// <param name="roundNo">The number of the round.</param>
        /// <param name="targetNo">The number of the target.</param>
        /// <param name="request">The athletes, at most three.</param>
        [HttpPut("fixtures/{fixtureId}/rounds/{roundNo}/targets/{targetNo}/athletes")]
        public async Task<ActionResult> UpdateAthletesAsync(int fixtureId, int roundNo, int targetNo, UpdateAthletesRequest request)
        {
            if (User?.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(User.Identity.Name))
            {
                return Unauthorized();
            }

            await dosService.SetAthletesAsync(fixtureId, roundNo, targetNo, (request?.Athletes ?? []).Select(a => a.ToModel()), User.Identity.Name);

            return NoContent();
        }


        [HttpPut("fixtures/{fixtureId}/rounds/{roundNo}/targets/{targetNo}/sets/{setNo}/score")]
        public async Task<ActionResult> UpdateSetScoreAsync(int fixtureId, int roundNo, int targetNo, int setNo, UpdateSetScoreRequest request)
        {
            if (User?.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(User.Identity.Name))
            {
                return Unauthorized();
            }

            await dosService.SetConfirmedSetScore(fixtureId, roundNo, targetNo, setNo, request?.Score, User.Identity.Name);

            return NoContent();

        }



        public class GetPhaseResponse : PhaseBase
        {
            /// <summary>
            /// The id of the fixture.
            /// </summary>
            public required int FixtureId { get; set; }

            /// <summary>
            /// The number of rounds in the match play chart (0 while no chart exists). Valid round numbers are 1 to RoundCount.
            /// </summary>
            public required int RoundCount { get; set; }
        }


        public class SetPhaseRequest : PhaseBase
        {
        }





        public abstract class PhaseBase
        {
            /// <summary>
            /// The number of the round. 
            /// </summary>
            public required int RoundNo { get; set; } = 0;
        }




        public class GetRoundResponse
        {
            /// <summary>
            /// The id of the fixture.
            /// </summary>
            public required int FixtureId { get; set; }


            /// <summary>
            /// The number of the round. This identifies which round's details are being retrieved.
            /// </summary>
            public required int RoundNo { get; set; }

            /// <summary>
            /// The number of rounds in the match play chart. Valid round numbers are 1 to RoundCount.
            /// </summary>
            public required int RoundCount { get; set; }

            /// <summary>
            /// The targets in the round. Each target contains information about the team, total set points, and set scores.
            /// </summary>
            public required TargetInformation[] Targets { get; set; }
        }

        public class TargetInformation
        {
            /// <summary>
            /// The target number. This identifies the specific target within the round.
            /// </summary>
            public required int TargetNo { get; set; }
            /// <summary>
            /// The name of the team associated with the target. This provides context about which team is competing on this target.
            /// </summary>
            public required string TeamName { get; set; }
            /// <summary>
            /// The total set points obtained by the team on this target.
            /// </summary>
            public required int TotalSetPoints { get; set; }
            /// <summary>
            /// The set scores for the team on this target.
            /// </summary>
            public required int?[] SetScores { get; set; }

            /// <summary>
            /// The athletes shooting on this target in this round, in the order they were recorded. Empty until they are recorded.
            /// </summary>
            public AthleteData[] Athletes { get; set; } = [];
        }

        public class UpdateAthletesRequest
        {
            /// <summary>
            /// The athletes shooting on the target, at most three. Their order is kept as sent. An empty list removes all athletes from the target.
            /// </summary>
            public required AthleteData[] Athletes { get; set; }
        }

        public class UpdateSetScoreRequest
        {
            /// <summary>
            /// The score to set for the specified set. This is the new score that will be recorded for the set.
            /// </summary>
            public required int? Score { get; set; }

        }
    }
}
