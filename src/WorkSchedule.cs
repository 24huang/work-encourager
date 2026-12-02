using System;

public class WorkSchedule
{
    public string Start = "09:00", End = "18:00", BreakStart = "12:00", BreakEnd = "13:00";
    public bool HasBreak = true, ManualDays = false;
    public int WorkMode = 1, Days = 22, SingleRest = 0;
    public string ManualMonth = DateTime.Today.ToString("yyyy-MM");
    public DateTime DoubleSaturday = new DateTime(2026, 10, 31);

    public void ValidateSchedule()
    {
        TimeSpan start, end, pause, resume;
        if (!TimeSpan.TryParseExact(Start, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out start) ||
            !TimeSpan.TryParseExact(End, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out end) || end <= start || end.TotalHours >= 24)
            throw new Exception("下班时间需晚于上班时间，请填写同一天内的班次。");
        if (HasBreak && (!TimeSpan.TryParseExact(BreakStart, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out pause) ||
            !TimeSpan.TryParseExact(BreakEnd, @"hh\:mm", System.Globalization.CultureInfo.InvariantCulture, out resume) || pause < start || resume > end || resume <= pause || resume - pause >= end - start))
            throw new Exception("午休需在上下班之间，结束时间晚于开始时间，并保留有效工时。");
        if (Days < 1 || Days > 31 || WorkMode < 0 || WorkMode > 2 || SingleRest < 0 || SingleRest > 6)
            throw new Exception("工作天数或休息制设置无效。");
        if (DoubleSaturday.DayOfWeek != DayOfWeek.Saturday)
            throw new Exception("大小周的参考日期请选择一个双休周的周六。");
    }
}

public sealed class HistoricalSchedule : WorkSchedule
{
    // 该份作息适用于此前月份，截止日不包含当天。
    public DateTime UntilMonth;
}
