using Fawkes.Api.Authentication;
using Fawkes.Core.Model;
using Fawkes.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

namespace Fawkes.Api.Controllers
{
    [Route("displays")]
    [ApiController]
    public class DisplaysController(IDeviceService deviceService, IDisplayService displayService, ITokenService tokenService, IConfiguration configuration) : ControllerBase
    {

        /// <summary>
        /// Registers a device and returns the access token, refresh token, and expiration time. Payload of the access token contains the device code issued during registration.
        /// </summary>
        /// <returns>Access token, refresh token, and expiration time.</returns>
        /// <exception cref="NotImplementedException"></exception>       
        [HttpGet("register")]
        public async Task<ActionResult<DeviceTokenResponse>> RegisterDeviceAsync()
        {

            // keinen neuen erzeugen wenn bearer token mitschickst.



            var device = await deviceService.RegisterNewDeviceAsync();




            return new DeviceTokenResponse()
            {
                DeviceCode = device.Code,
                AccessToken = tokenService.GenerateAccessTokenForDevice(device.Code),
                RefreshToken = tokenService.GenerateRefreshToken(),
                ExpiresIn = Convert.ToInt32(configuration["JwtDevice:ExpirationMinutes"] ?? "7200") * 60
            };




        }


        /// <summary>
        /// Returns the display data for the registered device. The display data includes the display type (Unassigned, None, Match) and any other relevant information.
        /// </summary>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        [Authorize]
        [HttpGet("data")]
        public async Task<ActionResult<DisplayDataResponse>> GetDisplayDataAsync()
        {
            var deviceCode = User.Claims.FirstOrDefault(c => c.Type == "device_code")?.Value;
            if (string.IsNullOrEmpty(deviceCode))
            {
                return Unauthorized();
            }

            var displayData = await displayService.GetDisplayDataAsync(deviceCode);

            if (displayData == null)
                return NotFound();


            return ConvertToResponse(displayData);
                
        }

        private ActionResult<DisplayDataResponse> ConvertToResponse(DisplayData displayData)
        {
            var result = new DisplayDataResponse() 
            { 
                DisplayType = DisplayType.None,
                DisplayTheme = ConvertToResponse(displayData.Theme)
            };

            if (displayData is UnassignedDisplayData unassignedDisplayData)
            {
                result.DisplayType = DisplayType.Unassigned;
                result.DeviceCode = unassignedDisplayData.DeviceCode;
            }

            if (displayData is MatchDisplayData matchDisplayData)
            {
                result.DisplayType = DisplayType.Match;
                result.Targets = ConvertTargets(matchDisplayData.Targets);
            }

            if (displayData is TableDisplayData tableDisplayData)
            {
                result.DisplayType = DisplayType.Table;
                result.LeagueTablePositions = ConvertPositions(tableDisplayData.Positions);
            }

            if (displayData is OverviewDisplayData overviewDisplayData)
            {
                result.DisplayType = DisplayType.Overview;
                result.OverviewLayout = overviewDisplayData.Layout.ToResponse();
                result.LeagueTablePositions = ConvertPositions(overviewDisplayData.Positions);
                result.Matches = overviewDisplayData.Matches.Select(m => new MatchDisplayDataResponse()
                {
                    MatchNo = m.MatchNo,
                    Targets = ConvertTargets(m.Targets) ?? []
                }).ToArray();
            }

            return result;
        }

        private static TargetDisplayData[]? ConvertTargets(IEnumerable<MatchDisplayData.MatchTargetDisplayData>? targets)
        {
            return targets?.Select(t => new TargetDisplayData()
            {
                TargetNo = t.TargetNo,
                TeamName = t.TeamName,
                SetScores = t.SetScores,
                Shots = t.Shots,
                Certainty = t.Certainty,
                Athletes = AthleteData.From(t.Athletes),
                CurrentSetScore = t.CurrentSetScore,
                CurrentSetConfirmed = t.IsConfirmed,
                SetPoints = t.SetPoints
            }).ToArray();
        }

        private static LeagueTablePosition[]? ConvertPositions(IEnumerable<Core.Model.LeagueTablePosition>? positions)
        {
            return positions?.Select(p => new LeagueTablePosition()
            {
                Rank = p.Rank,
                RankDifference = p.RankDifference,
                TeamName = p.TeamName,
                SetPointsWon = p.SetPointsWon,
                SetPointsLost = p.SetPointsLost,
                MatchPointsWon = p.MatchPointsWon,
                MatchPointsLost = p.MatchPointsLost
            }).ToArray();
        }

        private DisplayTheme ConvertToResponse(Core.Model.DisplayTheme theme)
        {
            return theme switch
            {
                Core.Model.DisplayTheme.Dark => DisplayTheme.Dark,
                Core.Model.DisplayTheme.Light => DisplayTheme.Light,
                _ => throw new ArgumentOutOfRangeException(nameof(theme), $"Not expected display theme value: {theme}"),
            };
        }


        /// <summary>
        /// Contains device registration inforamtion including access token, refresh token, and expiration time.
        /// </summary>
        public class DeviceTokenResponse
        {
            /// <summary>
            /// The unique code assigned to the device for identification purposes.
            /// </summary>
            public required string DeviceCode { get; set; }

            /// <summary>
            /// The access token issued to the device upon registration. This token is used for authenticating subsequent requests made by the device to the API.
            /// </summary>
            public required string AccessToken { get; set; }

            /// <summary>
            /// The refresh token issued to the device upon registration. This token can be used to obtain a new access token when the current one expires.
            /// </summary>
            public required string RefreshToken { get; set; }

            /// <summary>
            /// The expiration time of the access token in seconds. This indicates how long the access token is valid before it needs to be refreshed using the refresh token.
            /// </summary>
            public int ExpiresIn { get; set; }
        }

        /// <summary>
        /// Contains display data for the registered device, including the display type and any relevant information about the targets being displayed.
        /// </summary>
        public class DisplayDataResponse
        {
            /// <summary>
            /// The type of display currently being shown on the device.
            /// </summary>
            public required DisplayType DisplayType { get; set; }

            public required DisplayTheme DisplayTheme { get; set; } = DisplayTheme.Light;

            /// <summary>
            /// How the screen is split between the league table and the matches. Only set for the Overview display type.
            /// </summary>
            public OverviewLayout? OverviewLayout { get; set; }

            /// <summary>
            /// 
            /// </summary>
            public TargetDisplayData[]? Targets { get; set; }

            public LeagueTablePosition[]? LeagueTablePositions { get; set; }

            /// <summary>
            /// All matches of the current round, ordered by match number. Only set for the Overview display type; empty before the first round.
            /// </summary>
            public MatchDisplayDataResponse[]? Matches { get; set; }

            public string DeviceCode { get; set; }
        }

        /// <summary>
        /// Contains data relating to a target being displayed on the device, including the target number, team name, set scores, shots, current set score, and total set points.
        /// </summary>
        public class TargetDisplayData
        {
            /// <summary>
            /// Target number
            /// </summary>
            public int? TargetNo { get; set; }

            /// <summary>
            /// Name of the team.
            /// </summary>
            public string? TeamName { get; set; }

            /// <summary>
            /// List of set scores obtained by the team in the match so far.
            /// </summary>
            public int?[]? SetScores { get; set; }

            /// <summary>
            /// Shot values obtained by the team in the current set. 10 is encoded as "+" and "M" is encoded as "0". All other shot values are encoded as their respective integer values. For example, a shot value of 9 is encoded as "9". The shot values are concatenated into a single string. For example, if the team has shot 10, M, and 8 in the current set, the Shots property would be set to "+08".
            /// </summary>
            public string? Shots { get; set; }

            /// <summary>
            /// Certainty of each shot in Shots, one character per shot at the same position: "*" marks a shot the spotter marked as uncertain, a blank a certain one. Always as long as Shots.
            /// </summary>
            public string? Certainty { get; set; }

            /// <summary>
            /// The athletes shooting on this target in the current round, in the order they were recorded. Empty until they are recorded.
            /// </summary>
            public AthleteData[] Athletes { get; set; } = [];

            /// <summary>
            /// The current set score of the team in the match. This is the total score obtained by the team in the current set.
            /// </summary>
            public int? CurrentSetScore { get; set; }

            /// <summary>
            /// Indicates whether the current set score has been confirmed by the team. If true, the current set score is considered final and cannot be changed. If false, the current set score can still be modified.
            /// </summary>
            public bool CurrentSetConfirmed { get; set; }

            /// <summary>
            /// The total set points obtained by the team in the match. This is the total number of set points obtained by the team in the match so far.
            /// </summary>
            public int? SetPoints { get; set; }
        }

        /// <summary>
        /// One match of the current round on an Overview display.
        /// </summary>
        public class MatchDisplayDataResponse
        {
            /// <summary>
            /// Match number; match n is played on targets 2n-1 and 2n.
            /// </summary>
            public int MatchNo { get; set; }

            /// <summary>
            /// Both targets of the match, with the same fields as on a Match display.
            /// </summary>
            public TargetDisplayData[] Targets { get; set; } = [];
        }

        public class LeagueTablePosition
        {
            public int Rank { get; set; }

            public int RankDifference { get; set; }
            public string TeamName { get; set; } = string.Empty;

            public int SetPointsWon {  get; set; }
            public int SetPointsLost { get; set; }
            public int MatchPointsWon { get; set; }
            public int MatchPointsLost { get; set; }
        }


        public enum DisplayType
        {
            /// <summary>
            /// Display device currently not assigned to any fixture.
            /// </summary>
            Unassigned,

            /// <summary>
            /// Display device assigned to a fixture but not currently displaying any information.
            /// </summary>
            None,

            /// <summary>
            /// Display device assigned to a fixture and currently displaying information related to a match (e.g., scores, shots, etc.).
            /// </summary>
            Match,

            /// <summary>
            /// Display device showing table/standings information.
            /// </summary>
            Table,

            /// <summary>
            /// Display device showing the league table together with all matches of the current round.
            /// </summary>
            Overview
        }

        public enum DisplayTheme
        {
            /// <summary>
            /// 
            /// </summary>
            Light,

            Dark
        }



    }
}
