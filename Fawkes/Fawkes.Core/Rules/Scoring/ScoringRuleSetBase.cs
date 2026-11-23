using Fawkes.Core.Model;

namespace Fawkes.Core.Rules.Scoring
{
    public class ScoringRuleSetBase(int noOfSets, int noOfShotsPerSet, int noOfShootOffShotsForShootOff, bool xIsEleven = false) : IScoringRuleSet
    {
        public int MaxSetScore => noOfShotsPerSet * (xIsEleven ? 11 : 10);

        public virtual int? EvaluateScore(string shots)
        {
            var evaluatedShots = shots.Select(EvaluateShot).Where(_ => _ != null);

            if (evaluatedShots.Any())
            {
                return evaluatedShots.Sum();
            }
            else
            {
                return null; // No valid shots to evaluate
            }
        }

        protected virtual int EvaluateNoOfShots(string shots)
        {
            return shots.Select(EvaluateShot).Count(_ => _ != null);
        }

        public virtual Scoresheet EvaluateScoresheet(TargetData target)
        {

            var result = new Scoresheet(noOfSets, noOfShotsPerSet, noOfShootOffShotsForShootOff)
            {
                RoundNo = target.RoundNo,
                TargetNo = target.TargetNo,
                TeamName = target.TeamName,
                TeamId = target.TeamId,
                Athletes = target.Athletes ?? []
            };
            var shots = (target.Shots ?? string.Empty).ToArray();
            var certainty = (target.Certainty ?? string.Empty).ToArray();
            var setScores = new[]
            {
                target.ConfirmedSet01Score,
                target.ConfirmedSet02Score,
                target.ConfirmedSet03Score,
                target.ConfirmedSet04Score,
                target.ConfirmedSet05Score
            };
            // Every set is evaluated, even without shots: the DOS can confirm a score for a set the spotter never recorded.
            for (int setNo = 1; setNo <= noOfSets; setNo++)
            {
                result[setNo].Shots = new string(shots.Take(noOfShotsPerSet).ToArray());
                result[setNo].Score = setScores[setNo - 1] ?? EvaluateScore(result[setNo].Shots);
                result[setNo].NoOfShots = EvaluateNoOfShots(result[setNo].Shots);
                result[setNo].IsConfirmed = setScores[setNo - 1].HasValue;
                // Older rows have no certainty at all, so the markers are padded to the set's shots (blank = certain).
                result[setNo].Certainty = new string(certainty.Take(noOfShotsPerSet).ToArray()).PadRight(result[setNo].Shots.Length, ' ')[..result[setNo].Shots.Length];
                shots = shots.Skip(noOfShotsPerSet).ToArray();
                certainty = certainty.Skip(noOfShotsPerSet).ToArray();
            }
            return result;
        }

        protected int? EvaluateShot(char shot)
        {
            switch (shot)
            {
                case '-':
                    return xIsEleven ? 11 : 10;
                case '+':
                    return 10;
                case '9':
                    return 9;
                case '8':
                    return 8;
                case '7':
                    return 7;
                case '6':
                    return 6;
                case '5':
                    return 5;
                case '4':
                    return 4;
                case '3':
                    return 3;
                case '2':
                    return 2;
                case '1':
                    return 1;
                case '0':
                case 'M':
                case 'm':
                    return 0; // Miss
                default:
                    return null; // Invalid shot
            }

        }
    }
}
