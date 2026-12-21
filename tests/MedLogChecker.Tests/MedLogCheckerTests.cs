using Xunit;

public class MedLogCheckerTests
{
    private static DateTime T(int hour, int minute = 0) => new(2026, 1, 15, hour, minute, 0);

    [Fact]
    public void Sample1_ReturnsIssuesInTimeOrder()
    {
        ScheduledDose[] schedule =
        [
            new("R1", "Sertraline 50mg", T(8)),
            new("R1", "Sertraline 50mg", T(20)),
            new("R2", "Naltrexone 50mg", T(9)),
        ];
        Administration[] log =
        [
            new("R1", "Sertraline 50mg", T(8, 20), "S7"),
            new("R2", "Naltrexone 50mg", T(11, 30), "S3"),
        ];

        Assert.Equal(new[]
        {
            new Issue("Missed", "R2", "Naltrexone 50mg", T(9)),
            new Issue("Unscheduled", "R2", "Naltrexone 50mg", T(11, 30)),
            new Issue("Missed", "R1", "Sertraline 50mg", T(20)),
        }, MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void Sample2_DifferentDosageStringsDoNotMatch()
    {
        ScheduledDose[] schedule = [new("R1", "Lithium 300mg", T(8))];
        Administration[] log = [new("R1", "Lithium 600mg", T(8, 20), "S7")];

        Assert.Equal(new[]
        {
            new Issue("Missed", "R1", "Lithium 300mg", T(8)),
            new Issue("Unscheduled", "R1", "Lithium 600mg", T(8, 20)),
        }, MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void EmptySchedule_ReturnsAllAdministrationsAsUnscheduled()
    {
        Administration[] log = [new("R1", "Lithium 300mg", T(8), "S7")];

        Assert.Equal(new[] { new Issue("Unscheduled", "R1", "Lithium 300mg", T(8)) },
            MedLogChecker.Check([], log));
    }

    [Fact]
    public void EmptyLog_ReturnsAllDosesAsMissed()
    {
        ScheduledDose[] schedule = [new("R1", "Lithium 300mg", T(8))];

        Assert.Equal(new[] { new Issue("Missed", "R1", "Lithium 300mg", T(8)) },
            MedLogChecker.Check(schedule, []));
    }

    [Fact]
    public void BothEmpty_ReturnsNoIssues()
    {
        Assert.Empty(MedLogChecker.Check([], []));
    }

    [Theory]
    [InlineData(-60)]
    [InlineData(0)]
    [InlineData(60)]
    public void WithinInclusiveWindow_Matches(int offsetMinutes)
    {
        ScheduledDose[] schedule = [new("R1", "Lithium 300mg", T(8))];
        Administration[] log = [new("R1", "Lithium 300mg", T(8).AddMinutes(offsetMinutes), "S7")];

        Assert.Empty(MedLogChecker.Check(schedule, log));
    }

    [Theory]
    [InlineData(-61)]
    [InlineData(61)]
    public void OutsideWindow_ReturnsBothIssues(int offsetMinutes)
    {
        var givenAt = T(8).AddMinutes(offsetMinutes);
        ScheduledDose[] schedule = [new("R1", "Lithium 300mg", T(8))];
        Administration[] log = [new("R1", "Lithium 300mg", givenAt, "S7")];
        var missed = new Issue("Missed", "R1", "Lithium 300mg", T(8));
        var unscheduled = new Issue("Unscheduled", "R1", "Lithium 300mg", givenAt);

        Assert.Equal(offsetMinutes < 0 ? new[] { unscheduled, missed } : new[] { missed, unscheduled },
            MedLogChecker.Check(schedule, log));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    public void OneToOne_ReportsTheUnmatchedDoseOrAdministration(int doseCount, int administrationCount)
    {
        var schedule = Enumerable.Range(0, doseCount)
            .Select(i => new ScheduledDose("R1", "Lithium 300mg", T(8).AddMinutes(i * 30)));
        var log = Enumerable.Range(0, administrationCount)
            .Select(i => new Administration("R1", "Lithium 300mg", T(8).AddMinutes(i * 30), "S7"));

        var expectedType = doseCount > administrationCount ? "Missed" : "Unscheduled";
        Assert.Equal(new[] { new Issue(expectedType, "R1", "Lithium 300mg", T(8, 30)) },
            MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void Sample3_ExtraAdministrationIsUnscheduled()
    {
        ScheduledDose[] schedule = [new("R4", "Buprenorphine 8mg", T(8))];
        Administration[] log =
        [
            new("R4", "Buprenorphine 8mg", T(8), "S7"),
            new("R4", "Buprenorphine 8mg", T(8, 10), "S3"),
        ];

        Assert.Equal(new[] { new Issue("Unscheduled", "R4", "Buprenorphine 8mg", T(8, 10)) },
            MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void CloseDoses_SingleAdministrationMatchesEarlierDoseEvenIfLaterDoseIsCloser()
    {
        ScheduledDose[] schedule =
        [
            new("R4", "Buprenorphine 8mg", T(8, 30)),
            new("R4", "Buprenorphine 8mg", T(8)),
        ];
        Administration[] log = [new("R4", "Buprenorphine 8mg", T(8, 30), "S7")];

        Assert.Equal(new[] { new Issue("Missed", "R4", "Buprenorphine 8mg", T(8, 30)) },
            MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void CompetingBoundaryAdministrations_MatchesEarliestAndReportsLaterOne()
    {
        ScheduledDose[] schedule = [new("R4", "Buprenorphine 8mg", T(8))];
        Administration[] log =
        [
            new("R4", "Buprenorphine 8mg", T(9), "S3"),
            new("R4", "Buprenorphine 8mg", T(7), "S7"),
        ];

        Assert.Equal(new[] { new Issue("Unscheduled", "R4", "Buprenorphine 8mg", T(9)) },
            MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void GreedyMatching_UsesEarliestAdministrationRatherThanClosest()
    {
        ScheduledDose[] schedule =
        [
            new("R1", "Lithium 300mg", T(9)),
            new("R1", "Lithium 300mg", T(8)),
        ];
        Administration[] log =
        [
            new("R1", "Lithium 300mg", T(8), "S3"),
            new("R1", "Lithium 300mg", T(7), "S7"),
        ];

        Assert.Empty(MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void TooEarlyAdministration_IsSkippedBeforeMatchingNextAdministration()
    {
        ScheduledDose[] schedule = [new("R1", "Lithium 300mg", T(8))];
        Administration[] log =
        [
            new("R1", "Lithium 300mg", T(6, 59), "S7"),
            new("R1", "Lithium 300mg", T(8), "S3"),
        ];

        Assert.Equal(new[] { new Issue("Unscheduled", "R1", "Lithium 300mg", T(6, 59)) },
            MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void MissedDose_DoesNotConsumeAdministrationNeededByLaterDose()
    {
        ScheduledDose[] schedule =
        [
            new("R1", "Lithium 300mg", T(8)),
            new("R1", "Lithium 300mg", T(9)),
        ];
        Administration[] log = [new("R1", "Lithium 300mg", T(9, 1), "S7")];

        Assert.Equal(new[] { new Issue("Missed", "R1", "Lithium 300mg", T(8)) },
            MedLogChecker.Check(schedule, log));
    }

    [Theory]
    [InlineData(2, 1, "Missed")]
    [InlineData(1, 2, "Unscheduled")]
    public void DuplicateEntries_AreMatchedOnlyOnce(int doseCount, int administrationCount, string issueType)
    {
        var schedule = Enumerable.Repeat(new ScheduledDose("R1", "Lithium 300mg", T(8)), doseCount);
        var log = Enumerable.Repeat(new Administration("R1", "Lithium 300mg", T(8), "S7"), administrationCount);

        Assert.Equal(new[] { new Issue(issueType, "R1", "Lithium 300mg", T(8)) },
            MedLogChecker.Check(schedule, log));
    }

    [Theory]
    [InlineData("R2", "Lithium 300mg")]
    [InlineData("r1", "Lithium 300mg")]
    [InlineData("R1", "lithium 300mg")]
    [InlineData("R1", "Sertraline 50mg")]
    public void MatchingKey_RequiresExactResidentAndMedication(string residentId, string medication)
    {
        ScheduledDose[] schedule = [new("R1", "Lithium 300mg", T(8))];
        Administration[] log = [new(residentId, medication, T(8), "S7")];
        Issue[] expected =
        [
            new("Missed", "R1", "Lithium 300mg", T(8)),
            new("Unscheduled", residentId, medication, T(8)),
        ];

        Assert.Equal(expected.OrderBy(i => i.ResidentId, StringComparer.Ordinal),
            MedLogChecker.Check(schedule, log));
    }

    [Fact]
    public void Ordering_UsesTimeThenOrdinalResidentId()
    {
        ScheduledDose[] schedule =
        [
            new("R2", "Lithium 300mg", T(9)),
            new("R2", "Lithium 300mg", T(8)),
            new("R10", "Lithium 300mg", T(8)),
        ];
        Administration[] log = [new("r1", "Sertraline 50mg", T(8), "S7")];

        Assert.Equal(new[]
        {
            new Issue("Missed", "R10", "Lithium 300mg", T(8)),
            new Issue("Missed", "R2", "Lithium 300mg", T(8)),
            new Issue("Unscheduled", "r1", "Sertraline 50mg", T(8)),
            new Issue("Missed", "R2", "Lithium 300mg", T(9)),
        }, MedLogChecker.Check(schedule, log));
    }
}
