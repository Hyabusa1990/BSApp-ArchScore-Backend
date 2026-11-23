using Fawkes.Core.Model;

namespace Fawkes.Api.Controllers
{
    /// <summary>
    /// An athlete shooting for a team on a target.
    /// </summary>
    public class AthleteData
    {
        /// <summary>
        /// The athlete's number.
        /// </summary>
        public required int No { get; set; }

        /// <summary>
        /// The athlete's surname.
        /// </summary>
        public required string Surname { get; set; }

        /// <summary>
        /// The athlete's first names.
        /// </summary>
        public string? FirstNames { get; set; }

        internal static AthleteData[] From(IEnumerable<Athlete>? athletes)
            => athletes?.Select(a => new AthleteData { No = a.No, Surname = a.Surname, FirstNames = a.FirstNames }).ToArray() ?? [];

        internal Athlete ToModel() => new() { No = No, Surname = Surname, FirstNames = FirstNames ?? string.Empty };
    }
}
