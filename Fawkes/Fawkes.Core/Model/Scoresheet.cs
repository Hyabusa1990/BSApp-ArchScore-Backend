using System.Diagnostics.CodeAnalysis;

namespace Fawkes.Core.Model
{
    public class Scoresheet(int noOfSets, int noOfShotsPerSet, int noOfShootOffShotsForShootOff)
    {
        private Set[] sets = Enumerable.Range(1, noOfSets).Select(_ => new Set(noOfShotsPerSet)).ToArray();
        private Set shootOff = new Set(noOfShootOffShotsForShootOff);


        public int RoundNo { get; set; }
        public int TargetNo { get; set; }
        public int TeamId { get; set; }
        public string TeamName { get; set; }
        public IReadOnlyList<Athlete> Athletes { get; set; } = [];

        public int SetPoints { get; set; }
        public int? MatchPoints { get; set; }

        public int TotalScore => sets.Sum(_ => _.Score ?? 0);


        public Set this[int setNo]
        {
            get
            {
                if (setNo < 1 || setNo > noOfSets)
                    throw new ArgumentOutOfRangeException(nameof(setNo), $"Set number must be between 1 and {noOfSets}.");
                return sets[setNo - 1];
            }
        }

        public Set ShootOff => shootOff;

        public string AllShots => string.Concat(sets.Select(s => (s.Shots ?? string.Empty).PadRight(noOfShotsPerSet,' ')).Concat(new[] { (shootOff.Shots ?? string.Empty).PadRight(noOfShootOffShotsForShootOff,' ') }));

        // Same layout as AllShots, so every certainty marker stays in line with its shot.
        public string AllCertainty => string.Concat(sets.Select(s => (s.Certainty ?? string.Empty).PadRight(noOfShotsPerSet, ' ')).Concat(new[] { (shootOff.Certainty ?? string.Empty).PadRight(noOfShootOffShotsForShootOff, ' ') }));

        public IEnumerable<Set> Sets => sets;

        public class Set(int noOfShotsExpected)
        {
            public string Shots { get; set; } = string.Empty;
            /// <summary>One character per shot: '*' marks an uncertain shot, ' ' a certain one.</summary>
            public string Certainty { get; set; } = string.Empty;
            public int? Score { get; set; }
            public int NoOfShots { get; set; } = 0;
            public bool IsConfirmed { get; set; }
            public bool IsComplete => NoOfShots >= noOfShotsExpected;
        }
    }
}
