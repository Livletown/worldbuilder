// Polls.cs
//
// WHAT: the published polls: what institutes say, with the two errors of real
// polls:
//   - the LUCK of who is asked: of 1,000 people, a party with 30 % gets
//     between 27 % and 33 % (19 times out of 20);
//   - the SLANT of the institute: its method always reaches some voters more
//     easily than others. It belongs to the institute for the whole history,
//     so the average of all institutes can be wrong too, as in real life.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Makes the published polls (see the file header).</summary>
internal static class Polls
{
    /// <summary>The most institutes.</summary>
    public const int MostInstitutes = 20;

    /// <summary>The polls of one cycle about one election.</summary>
    /// <param name="society">The society.</param>
    /// <param name="electionId">The election.</param>
    /// <param name="cycle">The cycle.</param>
    /// <param name="opinion">The true opinion: the share of each party, from 0 to 1.</param>
    /// <returns>One poll per institute; none when nobody has an opinion.</returns>
    public static List<Poll> Of(Society society, string electionId, int cycle, IReadOnlyList<double> opinion)
    {
        List<Poll> polls = new List<Poll>();
        PartyLuck slantLuck = new PartyLuck(society, "slant" + electionId);
        for (int institute = 0; institute < Math.Min(society.Institutes, MostInstitutes); institute++)
        {
            double[] slants = slantLuck.Bells(Luck.For(society.Seed, "slant" + electionId, institute), institute);
            double[] reached = new double[opinion.Count];
            double sum = 0;
            for (int p = 0; p < reached.Length; p++)
            {
                double error = society.PollSlant / 100 * slants[p];
                reached[p] = opinion[p] <= 0 ? 0 : Math.Max(0.001, opinion[p] + error);
                sum += reached[p];
            }

            int asked = Math.Max(1, society.PollSample);
            long[] answers = new long[reached.Length];
            Luck.For(society.Seed, "poll" + electionId, cycle, institute).Share(asked, reached, answers);
            if (sum > 0)
            {
                polls.Add(new Poll(cycle, institute, new List<long>(answers).ConvertAll(answer => (double)answer / asked)));
            }
        }

        return polls;
    }

    /// <summary>The average of the polls of one cycle for each party.</summary>
    /// <param name="polls">The polls.</param>
    /// <param name="party">The party's place.</param>
    /// <returns>From 0 to 1, or null without a poll.</returns>
    public static double? Average(List<Poll> polls, int party)
    {
        double sum = 0;
        foreach (Poll poll in polls)
        {
            sum += poll.Shares[party];
        }

        return polls.Count == 0 ? null : sum / polls.Count;
    }
}
