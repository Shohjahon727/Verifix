namespace Verifix.Infrastructure.Utilities;

public static class LeaveHelper
{
    public static int CalculateInclusiveDays(DateOnly startDate, DateOnly endDate) =>
        endDate.DayNumber - startDate.DayNumber + 1;

    public static bool RequiresBalanceCheck(Domain.Enums.LeaveType leaveType) =>
        leaveType is Domain.Enums.LeaveType.Annual or Domain.Enums.LeaveType.Sick or Domain.Enums.LeaveType.Maternity;
}
