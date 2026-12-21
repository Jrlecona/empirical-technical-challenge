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
        var doses = schedule.ToList();
        var administrations = log.ToList();
        var issues = new List<Issue>();

        foreach (var dose in doses)
        {
            if (!administrations.Any(a => a.ResidentId == dose.ResidentId
                && a.Medication == dose.Medication
                && (a.GivenAt - dose.ScheduledAt).Duration() <= Window))
            {
                issues.Add(new Issue("Missed", dose.ResidentId, dose.Medication, dose.ScheduledAt));
            }
        }

        foreach (var administration in administrations)
        {
            if (!doses.Any(d => d.ResidentId == administration.ResidentId
                && d.Medication == administration.Medication
                && (d.ScheduledAt - administration.GivenAt).Duration() <= Window))
            {
                issues.Add(new Issue("Unscheduled", administration.ResidentId,
                    administration.Medication, administration.GivenAt));
            }
        }

        return issues.OrderBy(i => i.At)
            .ThenBy(i => i.ResidentId, StringComparer.Ordinal)
            .ToList();
    }
}
