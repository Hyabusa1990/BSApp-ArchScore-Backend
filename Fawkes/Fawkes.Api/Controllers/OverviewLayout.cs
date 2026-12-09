using Fawkes.Core.Exceptions;

namespace Fawkes.Api.Controllers
{
    /// <summary>
    /// How an Overview display splits the screen between the league table and the matches of the current round.
    /// </summary>
    public enum OverviewLayout
    {
        /// <summary>
        /// The league table gets two thirds of the screen, the matches one third. This is the default.
        /// </summary>
        TwoToOne,

        /// <summary>
        /// The league table and the matches get half of the screen each.
        /// </summary>
        OneToOne,

        /// <summary>
        /// The league table gets one third of the screen, the matches two thirds.
        /// </summary>
        OneToTwo
    }

    internal static class OverviewLayoutConversion
    {
        public static OverviewLayout ToResponse(this Core.Model.OverviewLayout layout) => layout switch
        {
            Core.Model.OverviewLayout.TwoToOne => OverviewLayout.TwoToOne,
            Core.Model.OverviewLayout.OneToOne => OverviewLayout.OneToOne,
            Core.Model.OverviewLayout.OneToTwo => OverviewLayout.OneToTwo,
            _ => throw new ArgumentOutOfRangeException(nameof(layout), $"Not expected overview layout value: {layout}")
        };

        public static Core.Model.OverviewLayout ToModel(this OverviewLayout layout) => layout switch
        {
            OverviewLayout.TwoToOne => Core.Model.OverviewLayout.TwoToOne,
            OverviewLayout.OneToOne => Core.Model.OverviewLayout.OneToOne,
            OverviewLayout.OneToTwo => Core.Model.OverviewLayout.OneToTwo,
            _ => throw new InvalidRequestException($"Unknown overview layout '{layout}'.", "INVALID_OVERVIEW_LAYOUT")
        };
    }
}
