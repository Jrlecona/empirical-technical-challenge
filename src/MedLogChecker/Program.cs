using System;
using System.Collections.Generic;

public static class Program
{
    static DateTime T(string hhmm) => DateTime.Parse($"2026-01-15 {hhmm}");

    public static void Main()
    {
        // Mocked data source: in production this comes from the platform's database.
        var schedule = new List<ScheduledDose> {
            new("R1", "Sertraline 50mg", T("08:00")),
            new("R1", "Sertraline 50mg", T("20:00")),
            new("R2", "Naltrexone 50mg", T("09:00")),
        };
        var log = new List<Administration> {
            new("R1", "Sertraline 50mg", T("08:20"), "S7"),
            new("R2", "Naltrexone 50mg", T("11:30"), "S3"),
        };
        foreach (var i in MedLogChecker.Check(schedule, log))
            Console.WriteLine($"{i.Type} {i.ResidentId} {i.Medication} {i.At:HH:mm}");
    }
}
