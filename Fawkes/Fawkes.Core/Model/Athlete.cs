namespace Fawkes.Core.Model
{
    /// <summary>
    /// An athlete shooting for a team on a target in one round. The order of the athletes is kept as entered.
    /// </summary>
    public class Athlete
    {
        public const int MaxPerTarget = 3;

        public int No { get; set; }
        public string Surname { get; set; } = string.Empty;
        public string FirstNames { get; set; } = string.Empty;
    }
}
