using System;
using System.Collections.Generic;
using System.Linq;

public record ScheduledDose(string ResidentId, string Medication, DateTime ScheduledAt);
public record Administration(string ResidentId, string Medication, DateTime GivenAt, string StaffId);
public record Issue(string Type, string ResidentId, string Medication, DateTime At);

public static class MedLogChecker
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(60);

    public static List<Issue> Check(IEnumerable<ScheduledDose> schedule, IEnumerable<Administration> log)
    {
        var doseGroups = schedule.ToLookup(d => (d.ResidentId, d.Medication));
        var administrationGroups = log.ToLookup(a => (a.ResidentId, a.Medication));
        var keys = doseGroups.Select(g => g.Key).Union(administrationGroups.Select(g => g.Key));
        var issues = new List<Issue>();

        foreach (var key in keys)
        {
            var doses = doseGroups[key].OrderBy(d => d.ScheduledAt).ToArray();
            var administrations = administrationGroups[key].OrderBy(a => a.GivenAt).ToArray();
            int doseIndex = 0;
            int administrationIndex = 0;

            while (doseIndex < doses.Length && administrationIndex < administrations.Length)
            {
                var dose = doses[doseIndex];
                var administration = administrations[administrationIndex];
                var offset = administration.GivenAt - dose.ScheduledAt;

                if (offset < -Window)
                {
                    // Too early for this dose and every remaining dose in the group.
                    issues.Add(new Issue("Unscheduled", administration.ResidentId,
                        administration.Medication, administration.GivenAt));
                    administrationIndex++;
                }
                else if (offset > Window)
                {
                    issues.Add(new Issue("Missed", dose.ResidentId, dose.Medication, dose.ScheduledAt));
                    doseIndex++;
                }
                else
                {
                    // Consume the earliest available pair within the inclusive window.
                    doseIndex++;
                    administrationIndex++;
                }
            }

            for (; doseIndex < doses.Length; doseIndex++)
            {
                var dose = doses[doseIndex];
                issues.Add(new Issue("Missed", dose.ResidentId, dose.Medication, dose.ScheduledAt));
            }

            for (; administrationIndex < administrations.Length; administrationIndex++)
            {
                var administration = administrations[administrationIndex];
                issues.Add(new Issue("Unscheduled", administration.ResidentId,
                    administration.Medication, administration.GivenAt));
            }
        }

        return issues.OrderBy(i => i.At)
            .ThenBy(i => i.ResidentId, StringComparer.Ordinal)
            .ToList();
    }
}
